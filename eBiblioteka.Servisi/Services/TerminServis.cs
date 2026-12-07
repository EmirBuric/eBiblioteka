using eBiblioteka.Modeli.DTOs;
using eBiblioteka.Modeli.Exceptions;
using eBiblioteka.Modeli.SearchObjects;
using eBiblioteka.Modeli.UpsertRequest;
using eBiblioteka.Servisi.Database;
using eBiblioteka.Servisi.Interfaces;
using eBiblioteka.Servisi.MLModels;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eBiblioteka.Servisi.Services
{
    public class TerminServis : BaseCRUDServis<TerminDTO, TerminSearchObject, Termin, TerminUpsertRequest, TerminUpsertRequest>, ITerminServis
    {
        private static readonly object _mlLock = new object();
        private static MLContext? _mlContext;
        private static ITransformer? _rfModel;

        private readonly ICitaonicaServis _citaonicaServis;
        public TerminServis(Db180105Context context, IMapper mapper, ICitaonicaServis citaonicaServis) : base(context, mapper)
        {
            _citaonicaServis = citaonicaServis;
        }

        public override IQueryable<Termin> AddFilter(TerminSearchObject search, IQueryable<Termin> query)
        {
            if (search.CitaonicaId != null)
            {
                query = query.Where(x => x.CitaonicaId == search.CitaonicaId);
            }

            if (search.KorisnikId != null)
            {
                query = query.Where(x => x.KorisnikId == search.KorisnikId);
            }

            if (search.JeRezervisan != null)
            {
                query = query.Where(x => x.JeRezervisan == search.JeRezervisan);
            }

            if (search.JeProsao != null)
            {
                query = query.Where(x => x.JeProsao == search.JeProsao);
            }

            if (search.DatumGTE != null)
            {
                query = query.Where(x => x.Datum >= search.DatumGTE);
            }

            if (search.DatumLTE != null)
            {
                query = query.Where(x => x.Datum >= search.DatumLTE);
            }
            if (!string.IsNullOrEmpty(search.ImePrezimeGTE))
            {
                query = query.Include(x => x.Korisnik).Where(x => (x.Korisnik.Ime + " " + x.Korisnik.Prezime).ToLower().StartsWith(search.ImePrezimeGTE));
            }

            return query;
        }

        public override IQueryable<Termin> AddInclude(IQueryable<Termin> query, TerminSearchObject? search = null)
        {
            query = query.Include("Korisnik");

            return base.AddInclude(query, search);
        }

        public override async Task<Termin> AddIncludeId(IQueryable<Termin> query, int id)
        {
            query = query.Include("Korisnik");

            var entity = await query.FirstOrDefaultAsync(x => x.TerminId == id);

            return entity;
        }

        public override Task BeforeInsert(TerminUpsertRequest insert, Termin entity, CancellationToken cancellationToken = default)
        {
            entity.JeRezervisan = false;
            return base.BeforeInsert(insert, entity, cancellationToken);
        }

        public override Task BeforeUpdate(TerminUpsertRequest update, Termin entity, CancellationToken cancellationToken = default)
        {
            entity.JeRezervisan = false;
            return base.BeforeUpdate(update, entity, cancellationToken);
        }

        public async Task GenerisiTermine()
        {
            var danas = DateOnly.FromDateTime(DateTime.Today);
            var sljedecaSedmica = danas.AddDays(7);

            var danStart = new TimeOnly(8, 0);
            var danEnd = new TimeOnly(20, 0);
            var citaonice = (await _citaonicaServis.GetPaged(new CitaonicaSearchObject())).ResultList;

            foreach (var citaonica in citaonice)
            {
                for (var datum = danas; datum < sljedecaSedmica; datum = datum.AddDays(1))
                {
                    for (var pocetak = danStart; pocetak < danEnd; pocetak = pocetak.AddMinutes(30))
                    {
                        var kraj = pocetak.AddMinutes(30);

                        bool postoji = await Context.Termins.AnyAsync(x =>
                            x.Datum == datum &&
                            x.Start == pocetak &&
                            x.Kraj == kraj &&
                            x.CitaonicaId == citaonica.CitaonicaId);

                        if (!postoji)
                        {
                            await Insert(new TerminUpsertRequest
                            {
                                Datum = datum,
                                Start = pocetak,
                                Kraj = kraj,
                                CitaonicaId = citaonica.CitaonicaId
                            });
                        }
                    }
                }
            }

        }

        public async Task Otkazi(int terminId)
        {
            var termin = await Context.Termins.FirstOrDefaultAsync(x => x.TerminId == terminId);
            if (termin == null)
                throw new UserException("Ne postoji termin sa poslanim ID-em");
            termin.KorisnikId=null;
            termin.JeRezervisan=false;

            await Context.SaveChangesAsync();
            InvalidirajModel();
        }

        public async Task ProvjeriJeLiProsao()
        {
            var danas = DateOnly.FromDateTime(DateTime.Today);
            var sad = TimeOnly.FromDateTime(DateTime.Now);

            var terminiZaOznaciti = await Context.Termins
                .Where(t => t.Datum <= danas && t.Start < sad && !t.JeProsao)
                .ToListAsync();

            foreach (var termin in terminiZaOznaciti)
            {
                termin.JeProsao = true;
            }

            await Context.SaveChangesAsync();
        }

        public async Task Rezervisi(RezervisiTerminRequest req)
        {
            var termin = await Context.Termins.FirstOrDefaultAsync(x => x.TerminId == req.TerminId);
            if (termin == null) 
            {
                throw new UserException("Ne postoji termin sa poslanim ID-em");
            }

            termin.KorisnikId = req.KorisnikId;
            termin.JeRezervisan=true;

            await Context.SaveChangesAsync();
            InvalidirajModel();
        }

        public async Task<List<TerminPredikcijaDTO>> PredikcijaPotraznje(int? citaonicaId = null, DateOnly? datum = null)
        {
            OsigurajTreniranjeModela();

            var query = Context.Termins.Where(x => !x.JeProsao);

            if (citaonicaId != null)
            {
                query = query.Where(x => x.CitaonicaId == citaonicaId);
            }

            if (datum != null)
            {
                query = query.Where(x => x.Datum == datum);
            }

            var termini = await query
                .OrderBy(x => x.Datum)
                .ThenBy(x => x.Start)
                .ToListAsync();

            var rezultati = new List<TerminPredikcijaDTO>(termini.Count);

            lock (_mlLock)
            {
                var predictionEngine = _mlContext!.Model.CreatePredictionEngine<TerminTrainingRow, TerminPredictionOutput>(_rfModel!);

                foreach (var termin in termini)
                {
                    var ulaz = KreirajTrainingRow(termin);
                    var predikcija = predictionEngine.Predict(ulaz);

                    float vjerovatnoca = 1f / (1f + MathF.Exp(-predikcija.Score));
                    if (float.IsNaN(vjerovatnoca) || float.IsInfinity(vjerovatnoca))
                    {
                        vjerovatnoca = predikcija.PredictedLabel ? 0.70f : 0.25f;
                    }

                    string nivoPotraznje = vjerovatnoca >= 0.65f
                        ? "Visoka"
                        : (vjerovatnoca >= 0.35f ? "Srednja" : "Niska");

                    rezultati.Add(new TerminPredikcijaDTO
                    {
                        TerminId = termin.TerminId,
                        CitaonicaId = termin.CitaonicaId,
                        Datum = termin.Datum,
                        Start = termin.Start,
                        Kraj = termin.Kraj,
                        PredvidjenaZauzetost = predikcija.PredictedLabel,
                        VjerovatnocaZauzetosti = (float)Math.Round(vjerovatnoca, 4),
                        NivoPotraznje = nivoPotraznje
                    });
                }
            }

            return rezultati;
        }

        private void OsigurajTreniranjeModela()
        {
            if (_rfModel == null)
            {
                lock (_mlLock)
                {
                    if (_rfModel == null)
                    {
                        TrenirajModel();
                    }
                }
            }
        }

        private static void InvalidirajModel()
        {
            lock (_mlLock)
            {
                _rfModel = null;
            }
        }

        private void TrenirajModel()
        {
            _mlContext ??= new MLContext(seed: 42);

            var trainingData = PripremiTreningPodatke();
            var dataView = _mlContext.Data.LoadFromEnumerable(trainingData);

            var pipeline = _mlContext.Transforms.Concatenate(
                    "Features",
                    nameof(TerminTrainingRow.CitaonicaId),
                    nameof(TerminTrainingRow.DanUSedmici),
                    nameof(TerminTrainingRow.SatPocetka),
                    nameof(TerminTrainingRow.TrajanjeMinuta),
                    nameof(TerminTrainingRow.JeVikend))
                .Append(_mlContext.BinaryClassification.Trainers.FastForest(
                    labelColumnName: nameof(TerminTrainingRow.Label),
                    featureColumnName: "Features",
                    numberOfLeaves: 12,
                    numberOfTrees: 50,
                    minimumExampleCountPerLeaf: 1));

            _rfModel = pipeline.Fit(dataView);
        }

        private List<TerminTrainingRow> PripremiTreningPodatke()
        {
            var dbTermini = Context.Termins
                .Where(x => x.CitaonicaId != null)
                .ToList();

            var rezervisani = dbTermini.Where(x => x.JeRezervisan == true).Select(KreirajTrainingRow).ToList();
            var slobodni = dbTermini.Where(x => x.JeProsao && x.JeRezervisan != true).Select(KreirajTrainingRow).ToList();
            if (!slobodni.Any())
            {
                slobodni = dbTermini.Where(x => x.JeRezervisan != true).Take(60).Select(KreirajTrainingRow).ToList();
            }

            var podaci = new List<TerminTrainingRow>();
            podaci.AddRange(rezervisani);
            podaci.AddRange(slobodni);

            if (rezervisani.Count < 5 || slobodni.Count < 5)
            {
                var citaonicaIds = Context.Citaonicas.Select(c => c.CitaonicaId).ToList();
                if (!citaonicaIds.Any())
                {
                    citaonicaIds.Add(1);
                }

                foreach (var cid in citaonicaIds)
                {
                    for (int dan = 0; dan <= 6; dan++)
                    {
                        bool jeVikend = dan == (int)DayOfWeek.Saturday || dan == (int)DayOfWeek.Sunday;
                        for (float sat = 8.0f; sat < 20.0f; sat += 0.5f)
                        {
                            bool visokaPotraznja = !jeVikend && sat >= 10.0f && sat <= 16.0f;
                            bool srednjaVikend = jeVikend && sat >= 11.0f && sat <= 14.0f;

                            podaci.Add(new TerminTrainingRow
                            {
                                CitaonicaId = cid,
                                DanUSedmici = dan,
                                SatPocetka = sat,
                                TrajanjeMinuta = 30f,
                                JeVikend = jeVikend ? 1f : 0f,
                                Label = visokaPotraznja || srednjaVikend
                            });
                        }
                    }
                }
            }

            return podaci;
        }

        private static TerminTrainingRow KreirajTrainingRow(Termin termin)
        {
            int dan = (int)termin.Datum.DayOfWeek;
            bool jeVikend = termin.Datum.DayOfWeek == DayOfWeek.Saturday || termin.Datum.DayOfWeek == DayOfWeek.Sunday;
            float satPocetka = termin.Start.Hour + (termin.Start.Minute / 60f);
            float trajanje = (float)(termin.Kraj - termin.Start).TotalMinutes;

            return new TerminTrainingRow
            {
                CitaonicaId = termin.CitaonicaId ?? 1,
                DanUSedmici = dan,
                SatPocetka = satPocetka,
                TrajanjeMinuta = trajanje > 0 ? trajanje : 30f,
                JeVikend = jeVikend ? 1f : 0f,
                Label = termin.JeRezervisan == true
            };
        }
    }
}
