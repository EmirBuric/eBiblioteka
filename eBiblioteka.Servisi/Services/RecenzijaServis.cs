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
    public class RecenzijaServis : BaseCRUDServis<RecenzijaDTO, RecenzijaSearchObject, Recenzija, RecenzijaUpsertRequest, RecenzijaUpsertRequest>, IRecenzijaServis
    {
        private static readonly object _mlLock = new object();
        private static MLContext? _mlContext;
        private static ITransformer? _rfModel;

        public RecenzijaServis(Db180105Context context, IMapper mapper) : base(context, mapper)
        {
        }

        public override IQueryable<Recenzija> AddFilter(RecenzijaSearchObject search, IQueryable<Recenzija> query)
        {
            if (search.KorisnikId != null)
            {
                query = query.Where(x => x.KorisnikId == search.KorisnikId);
            }

            if (search.KnjigaId != null)
            {
                query = query.Where(x => x.KnjigaId == search.KnjigaId);
            }

            if (search.OcjenaGTE != null)
            {
                query = query.Where(x => x.Ocjena >= search.OcjenaGTE);
            }

            if (search.OcjenaLTE != null)
            {
                query = query.Where(x => x.Ocjena <= search.OcjenaLTE);
            }

            if (!string.IsNullOrEmpty(search.NazivGTE))
            {
                query = query.Include(x => x.Knjiga).Where(x => x.Knjiga.Naziv.ToLower().StartsWith(search.NazivGTE));
            }

            if (!string.IsNullOrEmpty(search.ImePrezimeGTE))
            {
                query = query.Include(x => x.Korisnik).Where(x => (x.Korisnik.Ime + " " + x.Korisnik.Prezime).ToLower().StartsWith(search.ImePrezimeGTE));
            }
            if (search.Odobrena != null)
            {
                query = query.Where(x => x.Odobrena == search.Odobrena);
            }
            return base.AddFilter(search, query);
        }

        public override IQueryable<Recenzija> AddInclude(IQueryable<Recenzija> query, RecenzijaSearchObject? search = null)
        {
            query = query.Include("Korisnik");
            query = query.Include("Knjiga");

            return base.AddInclude(query, search);
        }

        public override Task BeforeInsert(RecenzijaUpsertRequest insert, Recenzija entity, CancellationToken cancellationToken = default)
        {
            if (Context.Recenzijas.Any(x => x.KorisnikId == insert.KorisnikId && x.KnjigaId == insert.KnjigaId))
            {
                throw new UserException("Vec ste ostavili recenziju za ovu knjigu");
            }
            var predikcija = PredvidiOdobrenjeInterno(insert.Ocjena, insert.Opis);
            entity.Odobrena = predikcija.PreporucenoOdobrenje;
            entity.DatumRecenzije = DateTime.Now;

            return base.BeforeInsert(insert, entity, cancellationToken);
        }

        public override Task BeforeUpdate(RecenzijaUpsertRequest update, Recenzija entity, CancellationToken cancellationToken = default)
        {
            var predikcija = PredvidiOdobrenjeInterno(update.Ocjena, update.Opis);
            entity.Odobrena = predikcija.PreporucenoOdobrenje;
            entity.DatumRecenzije = DateTime.Now;
            return base.BeforeUpdate(update, entity, cancellationToken);
        }

        public override async Task<Recenzija> AddIncludeId(IQueryable<Recenzija> query, int id)
        {
            query = query.Include("Korisnik");
            query = query.Include("Knjiga");

            var entity = await query.FirstOrDefaultAsync(x => x.RecenzijaId == id);

            return entity;
        }

        public async Task Odbij(int id)
        {
            var recenzija = await Context.Recenzijas.FirstOrDefaultAsync(x => x.RecenzijaId == id);
            if (recenzija == null)
            {
                throw new UserException("Nema recenzije sa ovim ID-em");
            }
            recenzija.Odobrena = false;
            Context.Update(recenzija);
            await Context.SaveChangesAsync();
            InvalidirajModel();
        }

        public async Task Prihvati(int id)
        {
            var recenzija = await Context.Recenzijas.FirstOrDefaultAsync(x => x.RecenzijaId == id);
            if (recenzija == null)
            {
                throw new UserException("Nema recenzije sa ovim ID-em");
            }
            recenzija.Odobrena = true;
            Context.Update(recenzija);
            await Context.SaveChangesAsync();
            InvalidirajModel();
        }

        public async Task<RecenzijaPredikcijaDTO> PredikcijaOdobrenja(int id)
        {
            var recenzija = await Context.Recenzijas.FirstOrDefaultAsync(x => x.RecenzijaId == id);
            if (recenzija == null)
            {
                throw new UserException("Nema recenzije sa ovim ID-em");
            }

            var predikcija = PredvidiOdobrenjeInterno(recenzija.Ocjena ?? 3, recenzija.Opis ?? string.Empty);
            predikcija.RecenzijaId = recenzija.RecenzijaId;
            return predikcija;
        }

        private RecenzijaPredikcijaDTO PredvidiOdobrenjeInterno(int ocjena, string? opis)
        {
            OsigurajTreniranjeModela();

            var tekst = (opis ?? string.Empty).Trim();
            var brojRijeci = tekst.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

            lock (_mlLock)
            {
                var predictionEngine = _mlContext!.Model.CreatePredictionEngine<RecenzijaTrainingRow, RecenzijaPredictionOutput>(_rfModel!);
                var result = predictionEngine.Predict(new RecenzijaTrainingRow
                {
                    Ocjena = ocjena,
                    DuzinaOpisa = tekst.Length,
                    BrojRijeci = brojRijeci,
                    Opis = tekst
                });

                float vjerovatnoca = 1f / (1f + MathF.Exp(-result.Score));
                if (float.IsNaN(vjerovatnoca) || float.IsInfinity(vjerovatnoca))
                {
                    vjerovatnoca = result.PredictedLabel ? 0.75f : 0.25f;
                }

                return new RecenzijaPredikcijaDTO
                {
                    PreporucenoOdobrenje = result.PredictedLabel,
                    VjerovatnocaOdobrenja = (float)Math.Round(vjerovatnoca, 4),
                    Score = result.Score
                };
            }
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

            var pipeline = _mlContext.Transforms.Text.FeaturizeText("OpisFeatures", nameof(RecenzijaTrainingRow.Opis))
                .Append(_mlContext.Transforms.Concatenate(
                    "Features",
                    nameof(RecenzijaTrainingRow.Ocjena),
                    nameof(RecenzijaTrainingRow.DuzinaOpisa),
                    nameof(RecenzijaTrainingRow.BrojRijeci),
                    "OpisFeatures"))
                .Append(_mlContext.BinaryClassification.Trainers.FastForest(
                    labelColumnName: nameof(RecenzijaTrainingRow.Label),
                    featureColumnName: "Features",
                    numberOfLeaves: 10,
                    numberOfTrees: 50,
                    minimumExampleCountPerLeaf: 1));

            _rfModel = pipeline.Fit(dataView);
        }

        private List<RecenzijaTrainingRow> PripremiTreningPodatke()
        {
            var podaci = Context.Recenzijas
                .Where(x => x.Odobrena != null && x.Ocjena != null)
                .ToList()
                .Select(x =>
                {
                    var tekst = (x.Opis ?? string.Empty).Trim();
                    return new RecenzijaTrainingRow
                    {
                        Ocjena = x.Ocjena!.Value,
                        DuzinaOpisa = tekst.Length,
                        BrojRijeci = tekst.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                        Opis = tekst,
                        Label = x.Odobrena!.Value
                    };
                })
                .ToList();

            int pozitivni = podaci.Count(x => x.Label);
            int negativni = podaci.Count(x => !x.Label);

            if (pozitivni < 3 || negativni < 3)
            {
                var bazniPrimjeri = new (int ocjena, string opis, bool odobrena)[]
                {
                    (5, "Masterpiece! Obavezno čitanje za sve ljubitelje književnosti.", true),
                    (4, "Vrlo zanimljiva knjiga, preporučujem svima!", true),
                    (5, "Fantastična priča za sve ljubitelje fantastike i magije.", true),
                    (4, "Dobra i zanimljiva knjiga, odlična za svaki dan.", true),
                    (5, "Izvanredno djelo sa dubokom porukom i odličnim likovima.", true),
                    (3, "Solidna knjiga, radnja je pomalo spora na početku ali kraj je dobar.", true),
                    (2, "Knjiga mi se nije svidjela zbog stila pisanja, ali tema je korektna.", true),
                    (1, "asdasd", false),
                    (1, "glupost bezveze spam", false),
                    (2, "...", false),
                    (1, "Užasno, ne čitajte ovo smeće!", false),
                    (3, "test 123", false)
                };

                foreach (var p in bazniPrimjeri)
                {
                    var tekst = p.opis.Trim();
                    podaci.Add(new RecenzijaTrainingRow
                    {
                        Ocjena = p.ocjena,
                        DuzinaOpisa = tekst.Length,
                        BrojRijeci = tekst.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                        Opis = tekst,
                        Label = p.odobrena
                    });
                }
            }

            return podaci;
        }
    }
}
