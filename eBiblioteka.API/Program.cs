using eBiblioteka.API.Auth;
using eBiblioteka.API.BackgroundServisi;
using eBiblioteka.API.Filteri;
using eBiblioteka.Servisi.Database;
using eBiblioteka.Servisi.Interfaces;
using eBiblioteka.Servisi.Izvjestaji;
using eBiblioteka.Servisi.Recommender;
using eBiblioteka.Servisi.Services;
using Mapster;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using RabbitMQ.Client;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddTransient<IAutorServis, AutorServis>();
builder.Services.AddTransient<IUlogaServis, UlogaServis>();
builder.Services.AddTransient<ITipClanarineServis, TipClanarineServis>();
builder.Services.AddTransient<IZanrServis, ZanrServis>();
builder.Services.AddTransient<IKorisniciServis, KorisnikServis>();
builder.Services.AddTransient<IKnjigaAutoriServis, KnjigaAutorServis>();
builder.Services.AddTransient<IKnjigaServis, KnjigaServis>();
builder.Services.AddTransient<IKorisnikIzabranaKnjigaServis, KorisnikIzabranaKnjigServis>();
builder.Services.AddTransient<IRezervacijaServis, RezervacijaServis>();
builder.Services.AddTransient<IRecenzijaServis, RecenzijaServis>();
builder.Services.AddTransient<ICitaonicaServis, CitaonicaServis>();
builder.Services.AddTransient<ITerminServis, TerminServis>();
builder.Services.AddTransient<IClanarinaServis, ClanarinaSerivis>();
builder.Services.AddHostedService<KreirajTerminServis>();
builder.Services.AddHostedService<ProvjeriJeLiTerminProsaoServis>();
builder.Services.AddHostedService<ProvjeriStatusClanarineServis>();

builder.Services.AddScoped<IRecommenderServis,RecommenderServis>();
builder.Services.AddScoped<IIzvejstajServis,IzvjestajServis>();

builder.Services.AddHttpContextAccessor();


builder.Services.AddControllers(x =>
{
    x.Filters.Add<ExceptionFilter>();
});


// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("basicAuth", new OpenApiSecurityScheme()
    {
        Type = SecuritySchemeType.Http,
        Scheme = "basic"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme
            {
                Reference= new OpenApiReference{Type=ReferenceType.SecurityScheme,Id="basicAuth"}
            },
            new string[]{}
        }
    });

});

var rabbitMqFactory = new ConnectionFactory() { HostName = builder.Configuration["RabbitMQ:HostName"] };
builder.Services.AddSingleton(rabbitMqFactory);

var connectionString = builder.Configuration.GetConnectionString("eBiblioteka");
builder.Services.AddDbContext<Db180105Context>(options =>
options.UseSqlServer(connectionString));

builder.Services.AddAuthentication("BasicAuthentication").
    AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>("BasicAuthentication", null);

builder.Services.AddMapster();

builder.Services.AddCors(options=>
{
    options.AddPolicy("AllowCORSOrigins", policy =>
    {
        policy.WithOrigins("http://localhost:60000")
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowCORSOrigins");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<Db180105Context>();
    if (context.Database.EnsureCreated())
    {
        context.Database.Migrate();

        if (!context.Zanrs.Any())
        {
            Console.WriteLine("Seed started");
            var now = DateTime.Now;

            // --- Zanrovi ---
            var zanrovi = new List<Zanr>
            {
                new Zanr { Naziv = "Klasična književnost" },
                new Zanr { Naziv = "Savremena književnost" },
                new Zanr { Naziv = "Naučna fantastika" },
                new Zanr { Naziv = "Fantazija" },
                new Zanr { Naziv = "Misterija/Triler" },
                new Zanr { Naziv = "Biografija" },
                new Zanr { Naziv = "Istorija" },
                new Zanr { Naziv = "Filozofija" },
                new Zanr { Naziv = "Ljubavni roman" },
                new Zanr { Naziv = "Dječja književnost" },
                new Zanr { Naziv = "Drama" },
                new Zanr { Naziv = "Krimi" },
                new Zanr { Naziv = "Poezija" }
            };
            context.Zanrs.AddRange(zanrovi);
            context.SaveChanges(); // Spremi prvo da dobiješ ID-jeve

            // --- Autori ---
            var autori = new List<Autor>
            {
                new Autor { Ime = "Ivo", Prezime = "Andrić", DatumRodjenja = new DateTime(1892, 10, 9), Biografija = "Jugoslovenski i bosanskohercegovački pisac, dobitnik Nobelove nagrade za književnost 1961. godine." },
                new Autor { Ime = "Meša", Prezime = "Selimović", DatumRodjenja = new DateTime(1910, 4, 26), Biografija = "Bosanskohercegovački pisac, jedan od najznačajnijih predstavnika jugoslovenske književnosti." },
                new Autor { Ime = "Branko", Prezime = "Ćopić", DatumRodjenja = new DateTime(1915, 1, 1), Biografija = "Bosanskohercegovački pisac poznat po djelima za djecu i mladež." },
                new Autor { Ime = "J.K.", Prezime = "Rowling", DatumRodjenja = new DateTime(1965, 7, 31), Biografija = "Britanska književnica, autorka serijala Harry Potter." },
                new Autor { Ime = "George", Prezime = "Orwell", DatumRodjenja = new DateTime(1903, 6, 25), Biografija = "Engleski novelist i esejista, poznat po djelima '1984' i 'Životinjska farma'." },
                new Autor { Ime = "Agatha", Prezime = "Christie", DatumRodjenja = new DateTime(1890, 9, 15), Biografija = "Engleska spisateljica detektivskih romana, jedna od najprodavanijih autora svih vremena." },
                new Autor { Ime = "Stephen", Prezime = "King", DatumRodjenja = new DateTime(1947, 9, 21), Biografija = "Američki pisac horora, nadnaravnog, suspensa, krimića i fantazije." },
                new Autor { Ime = "Isaac", Prezime = "Asimov", DatumRodjenja = new DateTime(1920, 1, 2), Biografija = "Američki pisac i profesor biohemije, poznat po djelima naučne fantastike." },
                new Autor { Ime = "Milan", Prezime = "Kundera", DatumRodjenja = new DateTime(1929, 4, 1), Biografija = "Čehoslovački i francuski pisac, poznat po filozofskim i egzistencijalnim romanima." },
                new Autor { Ime = "Danilo", Prezime = "Kiš", DatumRodjenja = new DateTime(1935, 2, 22), Biografija = "Srpski pisac i esejista, jedan od najvažnijih autora savremene jugoslovenske proze." },
                new Autor { Ime = "Sofokle", Prezime = "", DatumRodjenja = new DateTime(495, 1, 1), Biografija = "Starogrčki dramatičar i tvorac klasične tragedije." },
                new Autor { Ime = "Charles", Prezime = "Dickens", DatumRodjenja = new DateTime(1812, 2, 7), Biografija = "Engleski realistični romanopisac i kratki pisac poznat po društvenim romanima." },
                new Autor { Ime = "Fyodor", Prezime = "Dostoevski", DatumRodjenja = new DateTime(1821, 11, 11), Biografija = "Ruski pisac i filozof, jedan od najvažnijih autora svjetske književnosti." },
                new Autor { Ime = "Miroslav", Prezime = "Krleža", DatumRodjenja = new DateTime(1893, 7, 7), Biografija = "Hrvatski književnik, pjesnik i esejist, autor velikih djela moderne hrvatske kulture." },
                new Autor { Ime = "Isidora", Prezime = "Sekulić", DatumRodjenja = new DateTime(1877, 12, 16), Biografija = "Srpska književnica i esejistica, poznata po modernističkoj prozi i eseju." }
            };
            context.Autors.AddRange(autori);
            context.SaveChanges();

            // Dohvati žanrove po imenu da dobiješ njihove ID-jeve
            var klasicnaKnjizevnost = context.Zanrs.First(z => z.Naziv == "Klasična književnost");
            var savremenaKnjizevnost = context.Zanrs.First(z => z.Naziv == "Savremena književnost");
            var naucnaFantastika = context.Zanrs.First(z => z.Naziv == "Naučna fantastika");
            var fantazija = context.Zanrs.First(z => z.Naziv == "Fantazija");
            var misterija = context.Zanrs.First(z => z.Naziv == "Misterija/Triler");
            var djecjaKnjizevnost = context.Zanrs.First(z => z.Naziv == "Dječja književnost");
            var drama = context.Zanrs.First(z => z.Naziv == "Drama");
            var krimi = context.Zanrs.First(z => z.Naziv == "Krimi");
            var poezija = context.Zanrs.First(z => z.Naziv == "Poezija");

            // --- Knjige sa pravilnim ZanrId ---
            var knjige = new List<Knjiga>
            {
                new Knjiga { Naziv = "Na Drini ćuprija", KratkiOpis = "Historijski roman o životu na Drini kroz četiri stoljeća", GodinaIzdanja = 1945, ZanrId = klasicnaKnjizevnost.ZanrId, Kolicina = 5, Dostupna = true, KnjigaDana = true },
                new Knjiga { Naziv = "Derviš i smrt", KratkiOpis = "Roman o duhovnoj borbi derviša Ahmeda Nurudina", GodinaIzdanja = 1966, ZanrId = klasicnaKnjizevnost.ZanrId, Kolicina = 3, Dostupna = true, Preporuceno = true },
                new Knjiga { Naziv = "Ježeva kućica", KratkiOpis = "Zbirka pripovedaka za djecu", GodinaIzdanja = 1957, ZanrId = djecjaKnjizevnost.ZanrId, Kolicina = 8, Dostupna = true },
                new Knjiga { Naziv = "Harry Potter i Kamen mudraca", KratkiOpis = "Prvi roman iz serijala o mladom čarobnjaku", GodinaIzdanja = 1997, ZanrId = fantazija.ZanrId, Kolicina = 10, Dostupna = true, KnjigaDana = false, Preporuceno = true },
                new Knjiga { Naziv = "1984", KratkiOpis = "Distopijski roman o totalitarnom društvu", GodinaIzdanja = 1949, ZanrId = savremenaKnjizevnost.ZanrId, Kolicina = 4, Dostupna = true, Preporuceno = true },
                new Knjiga { Naziv = "Ubistvo u Orient ekspresu", KratkiOpis = "Klasični detektivski roman s Herkulom Poarotom", GodinaIzdanja = 1934, ZanrId = misterija.ZanrId, Kolicina = 6, Dostupna = true },
                new Knjiga { Naziv = "Carrie", KratkiOpis = "Horor roman o djevojci s telekinetičkim sposobnostima", GodinaIzdanja = 1974, ZanrId = misterija.ZanrId, Kolicina = 0, Dostupna = false },
                new Knjiga { Naziv = "Ja, robot", KratkiOpis = "Zbirka priča o robotima i umjetnoj inteligenciji", GodinaIzdanja = 1950, ZanrId = naucnaFantastika.ZanrId, Kolicina = 3, Dostupna = true },
                new Knjiga { Naziv = "Besnilo", KratkiOpis = "Roman o čovjeku koji se bori s vlastitim nemirom i frustracijama", GodinaIzdanja = 1969, ZanrId = savremenaKnjizevnost.ZanrId, Kolicina = 2, Dostupna = true, Preporuceno = true },
                new Knjiga { Naziv = "Knjiga o ljubavi", KratkiOpis = "Romantična priča o iskušenjima i zaljubljenosti", GodinaIzdanja = 2010, ZanrId = savremenaKnjizevnost.ZanrId, Kolicina = 7, Dostupna = true },
                new Knjiga { Naziv = "Antigona", KratkiOpis = "Klasična tragedija o sudbini, odanosti i slobodi", GodinaIzdanja = 441, ZanrId = klasicnaKnjizevnost.ZanrId, Kolicina = 4, Dostupna = true },
                new Knjiga { Naziv = "Velika očekivanja", KratkiOpis = "Roman o usponu i padovima jednog mladog čovjeka", GodinaIzdanja = 1861, ZanrId = drama.ZanrId, Kolicina = 5, Dostupna = true },
                new Knjiga { Naziv = "Zločin i kazna", KratkiOpis = "Psihoanalitička i društvena drama o krivici, grižnji savjesti i iskušenjima", GodinaIzdanja = 1866, ZanrId = krimi.ZanrId, Kolicina = 4, Dostupna = true, Preporuceno = true },
                new Knjiga { Naziv = "Pjesme", KratkiOpis = "Izbor pjesama koji otkriva unutarnju i emocionalnu ljepotu poezije", GodinaIzdanja = 2004, ZanrId = poezija.ZanrId, Kolicina = 6, Dostupna = true },
                new Knjiga { Naziv = "Mala priča o velikoj ljubavi", KratkiOpis = "Romantična priča o srcu, odlukama i novom početku", GodinaIzdanja = 2015, ZanrId = savremenaKnjizevnost.ZanrId, Kolicina = 9, Dostupna = true }
            };
            context.Knjigas.AddRange(knjige);
            context.SaveChanges();

            // --- Uloge ---
            var uloge = new List<Uloga>
            {
                new Uloga { Naziv = "Admin" },
                new Uloga { Naziv = "Korisnik" }
            };
            context.Ulogas.AddRange(uloge);
            context.SaveChanges();

            // --- Tip članarine ---
            var tipClanarini = new List<TipClanarine>
            {
                new TipClanarine { VrijemeTrajanja = 1, Cijena = 10 },
                new TipClanarine { VrijemeTrajanja = 3, Cijena = 25 },
                new TipClanarine { VrijemeTrajanja = 6, Cijena = 45 },
                new TipClanarine { VrijemeTrajanja = 12, Cijena = 80 }
            };
            context.TipClanarines.AddRange(tipClanarini);
            context.SaveChanges();

            // --- Čitaonice ---
            var citaonice = new List<Citaonica>
            {
                new Citaonica { Naziv = "Glavna čitaonica" },
                new Citaonica { Naziv = "Mala čitaonica" }
            };
            context.Citaonicas.AddRange(citaonice);
            context.SaveChanges();

            // --- Korisnici ---
            string passwordAdmin = "admin";
            string passwordKorisnik = "korisnik";

            string salt1 = GenerateSalt();
            string hash1 = GenerateHash(salt1, passwordAdmin);

            string salt2 = GenerateSalt();
            string hash2 = GenerateHash(salt2, passwordKorisnik);

            var korisnici = new List<Korisnik>
            {
                new Korisnik { Ime = "Admin", Prezime = "Admin", Email = "admin.admin@email.com", KorisnickoIme = "admin", LozinkaHash = hash1, LozinkaSalt = salt1, Telefon = "062-123-456" },
                new Korisnik { Ime = "Korisnik", Prezime = "Korisnik", Email = "korisnik.korisnik@email.com", KorisnickoIme = "korisnik", LozinkaHash = hash2, LozinkaSalt = salt2, Telefon = "062-234-567" },
                new Korisnik { Ime = "Alen", Prezime = "Islamovic", Email = "alen.islamovic@email.com", KorisnickoIme = "alen", LozinkaHash = hash2, LozinkaSalt = salt2, Telefon = "063-345-678" },
                new Korisnik { Ime = "Zeljko", Prezime = "Bebek", Email = "zeljko.bebek@email.com", KorisnickoIme = "zeljko", LozinkaHash = hash2, LozinkaSalt = salt2, Telefon = "064-456-789" },
                new Korisnik { Ime = "Lejla", Prezime = "Hodžić", Email = "lejla.hodzic@email.com", KorisnickoIme = "lejla", LozinkaHash = hash2, LozinkaSalt = salt2, Telefon = "061-111-222" },
                new Korisnik { Ime = "Mirza", Prezime = "Smajlović", Email = "mirza.smajlovic@email.com", KorisnickoIme = "mirza", LozinkaHash = hash2, LozinkaSalt = salt2, Telefon = "061-222-333" }
            };
            context.Korisniks.AddRange(korisnici);
            context.SaveChanges();

            var adminUloga = context.Ulogas.First(u => u.Naziv == "Admin");
            var korisnikUloga = context.Ulogas.First(u => u.Naziv == "Korisnik");

            var adminKorisnik = context.Korisniks.First(k => k.KorisnickoIme == "admin");
            var obicniKorisnik = context.Korisniks.First(k => k.KorisnickoIme == "korisnik");
            var alenKorisnik = context.Korisniks.First(k => k.KorisnickoIme == "alen");
            var zeljkoKorisnik = context.Korisniks.First(k => k.KorisnickoIme == "zeljko");
            var lejlaKorisnik = context.Korisniks.First(k => k.KorisnickoIme == "lejla");
            var mirzaKorisnik = context.Korisniks.First(k => k.KorisnickoIme == "mirza");

            // --- Korisničke uloge ---
            context.KorisnikUlogas.AddRange(
                new KorisnikUloga { KorisnikId = adminKorisnik.KorisnikId, UlogaId = adminUloga.UlogaId },
                new KorisnikUloga { KorisnikId = obicniKorisnik.KorisnikId, UlogaId = korisnikUloga.UlogaId },
                new KorisnikUloga { KorisnikId = alenKorisnik.KorisnikId, UlogaId = korisnikUloga.UlogaId },
                new KorisnikUloga { KorisnikId = zeljkoKorisnik.KorisnikId, UlogaId = korisnikUloga.UlogaId },
                new KorisnikUloga { KorisnikId = lejlaKorisnik.KorisnikId, UlogaId = korisnikUloga.UlogaId },
                new KorisnikUloga { KorisnikId = mirzaKorisnik.KorisnikId, UlogaId = korisnikUloga.UlogaId }
            );

            // --- Veze između knjiga i autora ---
            var ivoAndric = context.Autors.First(a => a.Prezime == "Andrić");
            var mesaSelimovic = context.Autors.First(a => a.Prezime == "Selimović");
            var brankoCopic = context.Autors.First(a => a.Prezime == "Ćopić");
            var jkRowling = context.Autors.First(a => a.Prezime == "Rowling");
            var georgeOrwell = context.Autors.First(a => a.Prezime == "Orwell");
            var agathaChristie = context.Autors.First(a => a.Prezime == "Christie");
            var stephenKing = context.Autors.First(a => a.Prezime == "King");
            var isaacAsimov = context.Autors.First(a => a.Prezime == "Asimov");
            var milanKundera = context.Autors.First(a => a.Prezime == "Kundera");
            var daniloKis = context.Autors.First(a => a.Prezime == "Kiš");
            var sofokle = context.Autors.First(a => a.Prezime == "");
            var charlesDickens = context.Autors.First(a => a.Prezime == "Dickens");
            var dostoevski = context.Autors.First(a => a.Prezime == "Dostoevski");
            var krleza = context.Autors.First(a => a.Prezime == "Krleža");
            var sekulic = context.Autors.First(a => a.Prezime == "Sekulić");

            var naDriniCuprija = context.Knjigas.First(k => k.Naziv == "Na Drini ćuprija");
            var dervisISmrt = context.Knjigas.First(k => k.Naziv == "Derviš i smrt");
            var jezevaKucica = context.Knjigas.First(k => k.Naziv == "Ježeva kućica");
            var harryPotter = context.Knjigas.First(k => k.Naziv == "Harry Potter i Kamen mudraca");
            var orwell1984 = context.Knjigas.First(k => k.Naziv == "1984");
            var orientEkspres = context.Knjigas.First(k => k.Naziv == "Ubistvo u Orient ekspresu");
            var carrie = context.Knjigas.First(k => k.Naziv == "Carrie");
            var jaRobot = context.Knjigas.First(k => k.Naziv == "Ja, robot");
            var besnilo = context.Knjigas.First(k => k.Naziv == "Besnilo");
            var knjigaOLjubavi = context.Knjigas.First(k => k.Naziv == "Knjiga o ljubavi");
            var antigona = context.Knjigas.First(k => k.Naziv == "Antigona");
            var velikoOcekivanje = context.Knjigas.First(k => k.Naziv == "Velika očekivanja");
            var zlocinIKazna = context.Knjigas.First(k => k.Naziv == "Zločin i kazna");
            var pjesme = context.Knjigas.First(k => k.Naziv == "Pjesme");
            var malaPricaOLjubavi = context.Knjigas.First(k => k.Naziv == "Mala priča o velikoj ljubavi");

            context.KnjigaAutors.AddRange(
                new KnjigaAutor { KnjigaId = naDriniCuprija.KnjigaId, AutorId = ivoAndric.AutorId },
                new KnjigaAutor { KnjigaId = dervisISmrt.KnjigaId, AutorId = mesaSelimovic.AutorId },
                new KnjigaAutor { KnjigaId = jezevaKucica.KnjigaId, AutorId = brankoCopic.AutorId },
                new KnjigaAutor { KnjigaId = harryPotter.KnjigaId, AutorId = jkRowling.AutorId },
                new KnjigaAutor { KnjigaId = orwell1984.KnjigaId, AutorId = georgeOrwell.AutorId },
                new KnjigaAutor { KnjigaId = orientEkspres.KnjigaId, AutorId = agathaChristie.AutorId },
                new KnjigaAutor { KnjigaId = carrie.KnjigaId, AutorId = stephenKing.AutorId },
                new KnjigaAutor { KnjigaId = jaRobot.KnjigaId, AutorId = isaacAsimov.AutorId },
                new KnjigaAutor { KnjigaId = besnilo.KnjigaId, AutorId = daniloKis.AutorId },
                new KnjigaAutor { KnjigaId = knjigaOLjubavi.KnjigaId, AutorId = milanKundera.AutorId },
                new KnjigaAutor { KnjigaId = antigona.KnjigaId, AutorId = sofokle.AutorId },
                new KnjigaAutor { KnjigaId = velikoOcekivanje.KnjigaId, AutorId = charlesDickens.AutorId },
                new KnjigaAutor { KnjigaId = zlocinIKazna.KnjigaId, AutorId = dostoevski.AutorId },
                new KnjigaAutor { KnjigaId = pjesme.KnjigaId, AutorId = sekulic.AutorId },
                new KnjigaAutor { KnjigaId = malaPricaOLjubavi.KnjigaId, AutorId = krleza.AutorId }
            );

            var tipClanarine1 = context.TipClanarines.First(t => t.VrijemeTrajanja == 1);
            var tipClanarine3 = context.TipClanarines.First(t => t.VrijemeTrajanja == 3);
            var tipClanarine6 = context.TipClanarines.First(t => t.VrijemeTrajanja == 6);

            // --- Članarine ---
            context.Clanarinas.AddRange(
                new Clanarina { StatusClanarine = true, DatumUplate = now.AddDays(-30), DatumIsteka = now.AddDays(30), KorisnikId = zeljkoKorisnik.KorisnikId, TipClanarineId = tipClanarine3.TipClanarineId },
                new Clanarina { StatusClanarine = true, DatumUplate = now.AddDays(-15), DatumIsteka = now.AddDays(75), KorisnikId = obicniKorisnik.KorisnikId, TipClanarineId = tipClanarine3.TipClanarineId },
                new Clanarina { StatusClanarine = false, DatumUplate = now.AddDays(-200), DatumIsteka = now.AddDays(-30), KorisnikId = alenKorisnik.KorisnikId, TipClanarineId = tipClanarine1.TipClanarineId },
                new Clanarina { StatusClanarine = true, DatumUplate = now.AddDays(-45), DatumIsteka = now.AddDays(45), KorisnikId = lejlaKorisnik.KorisnikId, TipClanarineId = tipClanarine6.TipClanarineId },
                new Clanarina { StatusClanarine = false, DatumUplate = now.AddDays(-120), DatumIsteka = now.AddDays(-10), KorisnikId = mirzaKorisnik.KorisnikId, TipClanarineId = tipClanarine1.TipClanarineId }
            );

            // --- Rezervacije ---
            context.Rezervacijas.AddRange(
                new Rezervacija { KnjigaId = naDriniCuprija.KnjigaId, KorisnikId = zeljkoKorisnik.KorisnikId, DatumRezervacije = now.AddDays(5), DatumVracanja = now.AddDays(19), Odobrena = null },
                new Rezervacija { KnjigaId = harryPotter.KnjigaId, KorisnikId = obicniKorisnik.KorisnikId, DatumRezervacije = now.AddDays(2), DatumVracanja = now.AddDays(12), Odobrena = null },
                new Rezervacija { KnjigaId = orwell1984.KnjigaId, KorisnikId = alenKorisnik.KorisnikId, DatumRezervacije = now.AddDays(1), Odobrena = null },
                new Rezervacija { KnjigaId = jezevaKucica.KnjigaId, KorisnikId = lejlaKorisnik.KorisnikId, DatumRezervacije = now.AddDays(7), DatumVracanja = now.AddDays(18), Odobrena = true },
                new Rezervacija { KnjigaId = velikoOcekivanje.KnjigaId, KorisnikId = mirzaKorisnik.KorisnikId, DatumRezervacije = now.AddDays(4), DatumVracanja = now.AddDays(15), Odobrena = null },
                new Rezervacija { KnjigaId = antigona.KnjigaId, KorisnikId = zeljkoKorisnik.KorisnikId, DatumRezervacije = now.AddDays(6), DatumVracanja = now.AddDays(12), Odobrena = true }
            );

            // --- Recenzije ---
            context.Recenzijas.AddRange(
                new Recenzija { Ocjena = 5, Opis = "Masterpiece! Obavezno čitanje za sve ljubitelje književnosti.", KnjigaId = naDriniCuprija.KnjigaId, KorisnikId = obicniKorisnik.KorisnikId, Odobrena = true, DatumRecenzije = now.AddDays(-10) },
                new Recenzija { Ocjena = 4, Opis = "Vrlo zanimljiva knjiga, preporučujem svima!", KnjigaId = harryPotter.KnjigaId, KorisnikId = obicniKorisnik.KorisnikId, Odobrena = true, DatumRecenzije = now.AddDays(-5) },
                new Recenzija { Ocjena = 5, Opis = "Klasik koji se mora pročitati. Orwell je genije!", KnjigaId = orwell1984.KnjigaId, KorisnikId = alenKorisnik.KorisnikId, Odobrena = null, DatumRecenzije = now.AddDays(-3) },
                new Recenzija { Ocjena = 3, Opis = "Okej knjiga, ali očekivao sam više.", KnjigaId = orientEkspres.KnjigaId, KorisnikId = obicniKorisnik.KorisnikId, Odobrena = false, DatumRecenzije = now.AddDays(-1) },
                new Recenzija { Ocjena = 5, Opis = "Fantastična priča za sve ljubitelje fantastike i magije.", KnjigaId = harryPotter.KnjigaId, KorisnikId = lejlaKorisnik.KorisnikId, Odobrena = true, DatumRecenzije = now.AddDays(-12) },
                new Recenzija { Ocjena = 4, Opis = "Dobra i zanimljiva knjiga, odlična za svaki dan.", KnjigaId = besnilo.KnjigaId, KorisnikId = mirzaKorisnik.KorisnikId, Odobrena = true, DatumRecenzije = now.AddDays(-8) }
            );

            // --- Korisnik izabrane knjige ---
            context.KorisnikIzabranaKnjigas.AddRange(
                new KorisnikIzabranaKnjiga { KnjigaId = dervisISmrt.KnjigaId, KorisnikId = alenKorisnik.KorisnikId, IsChecked = true, DatumRezervacije = now.AddDays(-7), DatumVracanja = now.AddDays(7) },
                new KorisnikIzabranaKnjiga { KnjigaId = jaRobot.KnjigaId, KorisnikId = obicniKorisnik.KorisnikId, IsChecked = true, DatumRezervacije = now.AddDays(-3), DatumVracanja = now.AddDays(11) },
                new KorisnikIzabranaKnjiga { KnjigaId = jezevaKucica.KnjigaId, KorisnikId = obicniKorisnik.KorisnikId, IsChecked = true, DatumRezervacije = now, DatumVracanja = now.AddDays(14) },
                new KorisnikIzabranaKnjiga { KnjigaId = knjigaOLjubavi.KnjigaId, KorisnikId = lejlaKorisnik.KorisnikId, IsChecked = false, DatumRezervacije = now.AddDays(-2), DatumVracanja = now.AddDays(18) },
                new KorisnikIzabranaKnjiga { KnjigaId = velikoOcekivanje.KnjigaId, KorisnikId = mirzaKorisnik.KorisnikId, IsChecked = true, DatumRezervacije = now.AddDays(-9), DatumVracanja = now.AddDays(5) }
            );

            context.SaveChanges();
            Console.WriteLine("Seed completed successfully!");
        }
    }
}

app.Run();

static string GenerateSalt()
{
    var byteArray = RNGCryptoServiceProvider.GetBytes(16);


    return Convert.ToBase64String(byteArray);
}

static string GenerateHash(string salt, string password)
{
    byte[] src = Convert.FromBase64String(salt);
    byte[] bytes = Encoding.Unicode.GetBytes(password);
    byte[] dst = new byte[src.Length + bytes.Length];

    System.Buffer.BlockCopy(src, 0, dst, 0, src.Length);
    System.Buffer.BlockCopy(bytes, 0, dst, src.Length, bytes.Length);

    HashAlgorithm algorithm = HashAlgorithm.Create("SHA1");
    byte[] inArray = algorithm.ComputeHash(dst);
    return Convert.ToBase64String(inArray);
}

