using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace eBiblioteka.Servisi.Database
{
    public static class DatabaseSeed
    {
        public static void Seed(Db180105Context context)
        {
            if (context.Database.EnsureCreated())
            {
                context.Database.Migrate();
            }

            // Pokreni seed ako je baza prazna ili ako joj nedostaje prošireni set podataka za ML modele
            if (!context.Zanrs.Any()
                || context.Knjigas.Count() < 200
                || context.Korisniks.Count() < 15
                || context.Termins.Count(t => t.JeProsao && t.JeRezervisan == true) < 150)
            {
                Console.WriteLine("Seed started");
                var now = DateTime.Now;

                // --- 1. Žanrovi (13 žanrova) ---
                var naziviZanrova = new[]
                {
                    "Drama",
                    "Dječja književnost",
                    "Fantazija",
                    "Naučna fantastika",
                    "Misterija/Triler",
                    "Poezija",
                    "Klasična književnost",
                    "Ljubavni roman",
                    "Istorija",
                    "Biografija",
                    "Filozofija",
                    "Savremena književnost",
                    "Krimi"
                };

                foreach (var naziv in naziviZanrova)
                {
                    if (!context.Zanrs.Any(z => z.Naziv == naziv && z.IsDeleted != true))
                    {
                        context.Zanrs.Add(new Zanr { Naziv = naziv, IsDeleted = false });
                    }
                }
                context.SaveChanges();

                var zanrMap = context.Zanrs
                    .Where(z => z.IsDeleted != true && z.Naziv != null)
                    .GroupBy(z => z.Naziv!)
                    .ToDictionary(g => g.Key, g => g.First().ZanrId);

                // --- 2. Uloge (2) ---
                var naziviUloga = new[] { "Admin", "Korisnik" };
                foreach (var naziv in naziviUloga)
                {
                    if (!context.Ulogas.Any(u => u.Naziv == naziv))
                    {
                        context.Ulogas.Add(new Uloga { Naziv = naziv });
                    }
                }
                context.SaveChanges();

                var adminUloga = context.Ulogas.First(u => u.Naziv == "Admin");
                var korisnikUloga = context.Ulogas.First(u => u.Naziv == "Korisnik");

                // --- 3. Tipovi članarine (4) ---
                var tipoviDef = new (int Trajanje, int Cijena)[]
                {
                    (1, 10),
                    (3, 25),
                    (6, 45),
                    (12, 80)
                };
                foreach (var t in tipoviDef)
                {
                    if (!context.TipClanarines.Any(x => x.VrijemeTrajanja == t.Trajanje))
                    {
                        context.TipClanarines.Add(new TipClanarine { VrijemeTrajanja = t.Trajanje, Cijena = t.Cijena });
                    }
                }
                context.SaveChanges();

                var tipoviClanarine = context.TipClanarines.OrderBy(t => t.VrijemeTrajanja).ToList();

                // --- 4. Čitaonice (3) ---
                var naziviCitaonica = new[] { "Glavna čitaonica", "Mala čitaonica", "Studentska čitaonica" };
                foreach (var naziv in naziviCitaonica)
                {
                    if (!context.Citaonicas.Any(c => c.Naziv == naziv))
                    {
                        context.Citaonicas.Add(new Citaonica { Naziv = naziv });
                    }
                }
                context.SaveChanges();

                var sveCitaonice = context.Citaonicas.OrderBy(c => c.CitaonicaId).ToList();

                // --- 5. Autori (40 autora) ---
                var autoriDef = new (string Ime, string Prezime, DateTime DatumRodjenja, string Biografija)[]
                {
                    ("Ivo", "Andrić", new DateTime(1892, 10, 9), "Nobelovac, autor 'Na Drini ćuprija' i 'Prokleta avlija'."),
                    ("Meša", "Selimović", new DateTime(1910, 4, 26), "Autor romana 'Derviš i smrt' i 'Tvrđava'."),
                    ("Branko", "Ćopić", new DateTime(1915, 1, 1), "Poznati pisac za djecu i odrasle."),
                    ("J.K.", "Rowling", new DateTime(1965, 7, 31), "Autorica serijala o Harryju Potteru."),
                    ("George", "Orwell", new DateTime(1903, 6, 25), "Autor '1984' i 'Životinjske farme'."),
                    ("Agatha", "Christie", new DateTime(1890, 9, 15), "Kraljica krimića."),
                    ("Stephen", "King", new DateTime(1947, 9, 21), "Majstor horora i trilera."),
                    ("Isaac", "Asimov", new DateTime(1920, 1, 2), "Autor naučne fantastike, serijal 'Zadužbina'."),
                    ("Milan", "Kundera", new DateTime(1929, 4, 1), "Češko-francuski pisac, autor 'Nepodnošljive lakoće postojanja'."),
                    ("Danilo", "Kiš", new DateTime(1935, 2, 22), "Autor 'Bašta, pepeo' i 'Grobnica za Borisa Davidoviča'."),
                    ("Sofokle", "Atinski", new DateTime(1753, 1, 1), "Starogrčki dramatičar, autor 'Antigone' i 'Kralja Edipa'."),
                    ("Charles", "Dickens", new DateTime(1812, 2, 7), "Engleski klasik, autor 'Velikih očekivanja' i 'Olivera Twista'."),
                    ("Fyodor", "Dostoevski", new DateTime(1821, 11, 11), "Ruski klasik, autor 'Zločina i kazne' i 'Braće Karamazovih'."),
                    ("Miroslav", "Krleža", new DateTime(1893, 7, 7), "Hrvatski književnik i enciklopedist."),
                    ("Isidora", "Sekulić", new DateTime(1877, 2, 16), "Srpska književnica i esejistkinja."),
                    ("Mak", "Dizdar", new DateTime(1917, 10, 17), "Bosanskohercegovački pjesnik, autor zbirke 'Kameni spavač'."),
                    ("Aleksa", "Šantić", new DateTime(1868, 5, 27), "Bosanskohercegovački pjesnik iz Mostara."),
                    ("Ćamil", "Sijarić", new DateTime(1913, 12, 18), "Pripovjedač i romansijer, autor 'Bihoraca'."),
                    ("Dževad", "Karahasan", new DateTime(1953, 1, 25), "Bosanskohercegovački književnik, dramatičar i esejist."),
                    ("Aleksandar", "Hemon", new DateTime(1964, 9, 9), "Savremeni bosanskohercegovački i američki pisac."),
                    ("J.R.R.", "Tolkien", new DateTime(1892, 1, 3), "Autor 'Gospodara prstenova' i 'Hobita'."),
                    ("Frank", "Herbert", new DateTime(1920, 10, 8), "Autor kultnog SF serijala 'Dina'."),
                    ("Arthur C.", "Clarke", new DateTime(1917, 12, 16), "Vizionar i autor '2001: Odiseja u svemiru'."),
                    ("Ursula K.", "Le Guin", new DateTime(1929, 10, 21), "Autorica fantastike i naučne fantastike."),
                    ("Leo", "Tolstoj", new DateTime(1828, 9, 9), "Ruski klasik, autor 'Rata i mira' i 'Ane Karenjine'."),
                    ("Albert", "Camus", new DateTime(1913, 11, 7), "Francuski filozof i književnik, autor 'Stranca' i 'Kuge'."),
                    ("Franz", "Kafka", new DateTime(1883, 7, 3), "Autor 'Procesa', 'Zamka' i 'Preobražaja'."),
                    ("Gabriel Garcia", "Marquez", new DateTime(1927, 3, 6), "Kolumbijski nobelovac, autor 'Sto godina samoće'."),
                    ("Haruki", "Murakami", new DateTime(1949, 1, 12), "Savremeni japanski pisac."),
                    ("Jane", "Austen", new DateTime(1775, 12, 16), "Engleska književnica, autorica 'Ponosa i predrasuda'."),
                    ("Ernest", "Hemingway", new DateTime(1899, 7, 21), "Američki nobelovac, autor 'Starca i mora'."),
                    ("Erich Maria", "Remarque", new DateTime(1898, 6, 22), "Njemački pisac, autor 'Na zapadu ništa novo'."),
                    ("Umberto", "Eco", new DateTime(1932, 1, 5), "Italijanski semiotičar i pisac, autor 'Imena ruže'."),
                    ("Arthur", "Conan Doyle", new DateTime(1859, 5, 22), "Tvorac detektiva Sherlocka Holmesa."),
                    ("Jo", "Nesbo", new DateTime(1960, 3, 29), "Norveški autor kriminalističkih romana."),
                    ("Yuval Noah", "Harari", new DateTime(1976, 2, 24), "Istoričar i autor knjige 'Sapiens'."),
                    ("Walter", "Isaacson", new DateTime(1952, 5, 20), "Autor poznatih biografija naučnika i inovatora."),
                    ("Friedrich", "Nietzsche", new DateTime(1844, 10, 15), "Njemački filozof i filolog."),
                    ("Platon", "Atinski", new DateTime(1753, 1, 1), "Starogrčki filozof, autor 'Države' i 'Odbrane Sokratove'."),
                    ("William", "Shakespeare", new DateTime(1753, 1, 1), "Najpoznatiji engleski dramatičar i pjesnik.")
                };

                foreach (var a in autoriDef)
                {
                    if (!context.Autors.Any(x => x.Ime == a.Ime && x.Prezime == a.Prezime && x.IsDeleted != true))
                    {
                        context.Autors.Add(new Autor
                        {
                            Ime = a.Ime,
                            Prezime = a.Prezime,
                            DatumRodjenja = a.DatumRodjenja,
                            Biografija = a.Biografija,
                            IsDeleted = false
                        });
                    }
                }
                context.SaveChanges();

                var sviAutori = context.Autors.Where(a => a.IsDeleted != true).ToList();
                Autor PronadjiAutora(string prezime, string ime = "")
                {
                    return sviAutori.FirstOrDefault(a =>
                               a.Prezime == prezime && (string.IsNullOrEmpty(ime) || a.Ime == ime))
                           ?? sviAutori.First();
                }

                // --- 6. Knjige (210 knjiga u 13 žanrova) i KnjigaAutor veze ---
                var knjigeDef = new (string Naziv, string KratkiOpis, int GodinaIzdanja, string ZanrNaziv, string AutorPrezime)[]
                {
                    // Originalnih 15 knjiga
                    ("Na Drini ćuprija", "Hronika višegradske kasabe i mosta Mehmed-paše Sokolovića kroz vijekove.", 1945, "Drama", "Andrić"),
                    ("Derviš i smrt", "Filozofsko-psihološki roman o šejhu Ahmedu Nurudinu u suočenju sa dogmom i vlašću.", 1966, "Drama", "Selimović"),
                    ("Ježeva kućica", "Omiljena poema za djecu o Ježurki Ježiću i ljubavi prema vlastitom domu.", 1949, "Dječja književnost", "Ćopić"),
                    ("Harry Potter i Kamen mudraca", "Prva godina mladog čarobnjaka Harryja Pottera u školi vještičarenja i čarobnjaštva Hogwarts.", 1997, "Fantazija", "Rowling"),
                    ("1984", "Distopijski klasik o totalitarnom društvu, Velikom Bratu i kontroli misli.", 1949, "Naučna fantastika", "Orwell"),
                    ("Ubistvo u Orient ekspresu", "Hercule Poirot istražuje misteriozno ubistvo u snijegom zametenom vozu.", 1934, "Misterija/Triler", "Christie"),
                    ("Carrie", "Horor roman o povučenoj tinejdžerki sa telekinetičkim moćima.", 1974, "Misterija/Triler", "King"),
                    ("Ja, robot", "Zbirka priča o robotima i tri zakona robotike koji oblikuju budućnost čovječanstva.", 1950, "Naučna fantastika", "Asimov"),
                    ("Besnilo", "Napeti triler o izbijanju smrtonosnog virusa na londonskom aerodromu Heathrow.", 1983, "Misterija/Triler", "Kiš"),
                    ("Knjiga o ljubavi", "Romantična i melanholična priča o ljubavi, sjećanju i prolaznosti.", 1984, "Ljubavni roman", "Kundera"),
                    ("Antigona", "Antička tragedija o sukobu moralnog zakona pojedinca i državnog zakona.", 1800, "Klasična književnost", "Atinski"),
                    ("Velika očekivanja", "Priča o odrastanju siročeta Pipa, tajanstvenom dobročinitelju i neuzvraćenoj ljubavi.", 1861, "Klasična književnost", "Dickens"),
                    ("Zločin i kazna", "Psihološki roman o studentu Raskoljnikovu, moralnoj dilemi, krivici i iskupljenju.", 1866, "Klasična književnost", "Dostoevski"),
                    ("Pjesme", "Antologijska zbirka lirske i misaone poezije.", 1920, "Poezija", "Sekulić"),
                    ("Mala priča o velikoj ljubavi", "Emotivni ljubavni roman o susretu dvoje ljudi u vrtlogu istorijskih promjena.", 1930, "Ljubavni roman", "Krleža"),

                    // Drama (15 dodatnih)
                    ("Prokleta avlija", "Priča o carigradskom zatvoru kao metafori svijeta, vlasti i ljudske sudbine.", 1954, "Drama", "Andrić"),
                    ("Travnička hronika", "Roman o konzularnim vremenima u Travniku na početku 19. vijeka.", 1945, "Drama", "Andrić"),
                    ("Gospođica", "Psihološki portret opsesivne štedljivosti i usamljenosti.", 1945, "Drama", "Andrić"),
                    ("Tvrđava", "Priča o Ahmetu Šabi, povratniku iz rata koji traži mir i ljubav u Sarajevu.", 1970, "Drama", "Selimović"),
                    ("Ostrvo", "Roman o bračnom paru na usamljenom ostrvu i preispitivanju smisla života.", 1974, "Drama", "Selimović"),
                    ("Krug", "Nedovršeni roman o mladom čovjeku između ideala i stvarnosti.", 1983, "Drama", "Selimović"),
                    ("Glembajevi", "Porodična drama o usponu i moralnom padu zagrebačke patricijske porodice.", 1932, "Drama", "Krleža"),
                    ("Povratak Filipa Latinovicza", "Modernistički roman o umjetniku u potrazi za identitetom.", 1932, "Drama", "Krleža"),
                    ("Na rubu pameti", "Roman o pojedincu koji se suprotstavlja licemjerju građanskog društva.", 1938, "Drama", "Krleža"),
                    ("Bašta, pepeo", "Lirsko-dramska evociranja djetinjstva u sjeni Drugog svjetskog rata.", 1965, "Drama", "Kiš"),
                    ("Grobnica za Borisa Davidoviča", "Sedam poglavlja jedne zajedničke povjesti o totalitarizmu.", 1976, "Drama", "Kiš"),
                    ("Bihorci", "Snažna društvena drama o životu ljudi u Sandžaku između dva rata.", 1956, "Drama", "Sijarić"),
                    ("Konak", "Historijska drama o sudbinama ljudi u osmanskom periodu.", 1971, "Drama", "Sijarić"),
                    ("Istočni diwan", "Složena dramska proza o islamskom svijetu, mistici i racionalizmu.", 1989, "Drama", "Karahasan"),
                    ("Šahrijarov prsten", "Roman o ljubavi, pripovijedanju i sudbini u Sarajevu.", 1994, "Drama", "Karahasan"),

                    // Dječja književnost (15 dodatnih)
                    ("Orlovi rano lete", "Avanture družine dječaka u proplanku Prokinog gaja.", 1957, "Dječja književnost", "Ćopić"),
                    ("Magareće godine", "Duhovita i topla priča o odrastanju u internatu u Bihaću.", 1960, "Dječja književnost", "Ćopić"),
                    ("Doživljaji mačka Toše", "Vesela priča o mačku Toši i mlinaru Triši.", 1954, "Dječja književnost", "Ćopić"),
                    ("Bašta sljezove boje", "Zbirka poetskih priča posvećenih djetinjstvu i djedu Radu.", 1970, "Dječja književnost", "Ćopić"),
                    ("Glava u klancu, noge na vrancu", "Šaljive pripovijetke za mlade čitaoce.", 1971, "Dječja književnost", "Ćopić"),
                    ("Priče ispod zmajevih krila", "Bajkovite priče o prijateljstvu i hrabrosti.", 1950, "Dječja književnost", "Ćopić"),
                    ("U carstvu leptirova i medvjeda", "Slikovite priče o prirodi i životinjama za najmlađe.", 1952, "Dječja književnost", "Ćopić"),
                    ("Oliver Twist", "Dirljiva priča o dječaku bez roditelja u viktorijanskom Londonu.", 1838, "Dječja književnost", "Dickens"),
                    ("Božićna priča", "Klasična pripovijest o Ebenezaru Scroogeu i duhu Božića.", 1843, "Dječja književnost", "Dickens"),
                    ("David Copperfield", "Topla priča o odrastanju, prijateljstvu i životnim izazovima.", 1850, "Dječja književnost", "Dickens"),
                    ("Bajke sa čarobnog brijega", "Zbirka maštovitih bajki za djecu.", 1998, "Dječja književnost", "Rowling"),
                    ("Čudesne zvijeri i gdje ih naći", "Ilustrovani vodič kroz magična stvorenja čarobnjačkog svijeta.", 2001, "Dječja književnost", "Rowling"),
                    ("Pripovijesti Barda Beedlea", "Pet čarobnjačkih bajki punih mudrosti i humora.", 2008, "Dječja književnost", "Rowling"),
                    ("Roverandom", "Bajka o malom psu pretvorenom u igračku koji putuje na Mjesec.", 1998, "Dječja književnost", "Tolkien"),
                    ("Pisma Djeda Mraza", "Zbirka toplih prazničnih priča i pisama sa Sjevernog pola.", 1976, "Dječja književnost", "Tolkien"),

                    // Fantazija (16 dodatnih)
                    ("Harry Potter i Odaja tajni", "Druga godina u Hogwartsu donosi drevnu tajnu skrivenu u dvorcu.", 1998, "Fantazija", "Rowling"),
                    ("Harry Potter i Zatočenik Azkabana", "Bijeg Siriusa Blacka iz Azkabana otkriva tajne Harryjeve prošlosti.", 1999, "Fantazija", "Rowling"),
                    ("Harry Potter i Plameni pehar", "Tromagijom turnir stavlja Harryja pred opasne čarobnjačke izazove.", 2000, "Fantazija", "Rowling"),
                    ("Harry Potter i Red feniksa", "Dumbledoreova armija se priprema za povratak mračnih sila.", 2003, "Fantazija", "Rowling"),
                    ("Harry Potter i Princ miješane krvi", "Otkrivanje tajni horkruksa i prošlosti Lorda Voldemorta.", 2005, "Fantazija", "Rowling"),
                    ("Harry Potter i Darovi smrti", "Epska završnica borbe za opstanak čarobnjačkog svijeta.", 2007, "Fantazija", "Rowling"),
                    ("Hobit", "Avantura Bilba Bagginsa sa patuljcima u pohodu na zmaja Smauga.", 1937, "Fantazija", "Tolkien"),
                    ("Gospodar prstenova: Družina prstena", "Početak epskog putovanja ka Uništenju Jedinog Prstena.", 1954, "Fantazija", "Tolkien"),
                    ("Gospodar prstenova: Dvije kule", "Podijeljena družina vodi bitke za spas Međuzemlja.", 1954, "Fantazija", "Tolkien"),
                    ("Gospodar prstenova: Povratak kralja", "Posljednja bitka za Gondor i sudbina Prstena na Kletoj gori.", 1955, "Fantazija", "Tolkien"),
                    ("Silmarilion", "Mitološka povjest Prvog doba Međuzemlja i drevnih vilenjaka.", 1977, "Fantazija", "Tolkien"),
                    ("Hurinova djeca", "Tragična saga o Turinu Turambaru iz drevnih dana Međuzemlja.", 2007, "Fantazija", "Tolkien"),
                    ("Čarobnjak Zemljomorja", "Priča o mladom magu Gedu i njegovom suočavanju sa vlastitom sjenom.", 1968, "Fantazija", "Le Guin"),
                    ("Grobnice Atuana", "Druga knjiga sage o Zemljomorju i labirintu drevnih moći.", 1971, "Fantazija", "Le Guin"),
                    ("Najdalja obala", "Putovanje arhipelagom Zemljomorja kako bi se vratila ravnoteža svijeta.", 1972, "Fantazija", "Le Guin"),
                    ("Tehanu", "Zrela i duboka priča o preobražaju i mudrosti na ostrvu Gont.", 1990, "Fantazija", "Le Guin"),

                    // Naučna fantastika (16 dodatnih)
                    ("Životinjska farma", "Alegorijska satira o revoluciji i korupciji moći.", 1945, "Naučna fantastika", "Orwell"),
                    ("Zadužbina", "Hari Seldon i psihohistorija predviđaju pad Galaktičkog Carstva.", 1951, "Naučna fantastika", "Asimov"),
                    ("Zadužbina i Carstvo", "Drugi dio galaktičke sage o usponu nove civilizacije.", 1952, "Naučna fantastika", "Asimov"),
                    ("Druga Zadužbina", "Tajna zajednica mentalika čuva Seldonov plan iz sjene.", 1953, "Naučna fantastika", "Asimov"),
                    ("Čelične pećine", "Detektiv Elijah Baley i robot R. Daneel Olivaw rješavaju ubistvo.", 1954, "Naučna fantastika", "Asimov"),
                    ("Golo sunce", "Istraga zločina na planeti Solariji gdje ljudi žive u izolaciji.", 1957, "Naučna fantastika", "Asimov"),
                    ("Bogovi lično", "Priča o paralelnom univerzumu i cijeni besplatne energije.", 1972, "Naučna fantastika", "Asimov"),
                    ("Dina", "Epska naučnofantastična saga o pustinjskoj planeti Arrakis i začinu.", 1965, "Naučna fantastika", "Herbert"),
                    ("Mesija Dine", "Nastavak priče o Paulu Atreidesu kao caru poznatog svemira.", 1969, "Naučna fantastika", "Herbert"),
                    ("Djeca Dine", "Nova generacija porodice Atreides suočava se sa sudbinom Arrakisa.", 1976, "Naučna fantastika", "Herbert"),
                    ("Božanski car Dine", "Hiljadugodišnja vladavina Leta II i Zlatna staza čovječanstva.", 1981, "Naučna fantastika", "Herbert"),
                    ("2001: Odiseja u svemiru", "Susret čovječanstva sa tajanstvenim monolitom i umjetnom inteligencijom HAL 9000.", 1968, "Naučna fantastika", "Clarke"),
                    ("Sastanak sa Ramom", "Istraživanje ogromnog cilindričnog vanzemaljskog broda u Sunčevom sistemu.", 1973, "Naučna fantastika", "Clarke"),
                    ("Kraj djetinjstva", "Dolazak mirnih vanzemaljskih Gospodara mijenja evoluciju ljudi.", 1953, "Naučna fantastika", "Clarke"),
                    ("Lijeva ruka tame", "Izaslanik na ledenoj planeti Gethen upoznaje sasvim drugačije društvo.", 1969, "Naučna fantastika", "Le Guin"),
                    ("Čovjek praznih šaka", "Filozofski SF roman o utopiji, slobodi i granicama društva.", 1974, "Naučna fantastika", "Le Guin"),

                    // Misterija/Triler (16 dodatnih)
                    ("Deset malih crnaca", "Deset stranaca na pustom ostrvu suočava se sa optužbama iz prošlosti.", 1939, "Misterija/Triler", "Christie"),
                    ("Smrt na Nilu", "Krstarenje Egiptom pretvara se u zamršenu istragu Herculea Poirota.", 1937, "Misterija/Triler", "Christie"),
                    ("Ubistvo Rogera Ackroyda", "Jedan od najpoznatijih preokreta u historiji detektivskog romana.", 1926, "Misterija/Triler", "Christie"),
                    ("Abeceda ubistava", "Poirot lovi serijskog ubicu koji ostavlja željeznički red vožnje.", 1936, "Misterija/Triler", "Christie"),
                    ("Zavjesa", "Posljednji slučaj Herculea Poirota na imanju Styles.", 1975, "Misterija/Triler", "Christie"),
                    ("Isijavanje", "Zimski čuvar hotela Overlook tone u ludilo u izolovanim planinama.", 1977, "Misterija/Triler", "King"),
                    ("Misery", "Pisac postaje zatočenik svog najopsesivnijeg obožavaoca.", 1987, "Misterija/Triler", "King"),
                    ("Zelena milja", "Potresna priča o čuvarima i osuđenicima sa natprirodnim darom.", 1996, "Misterija/Triler", "King"),
                    ("Institut", "Djeca sa posebnim sposobnostima zatvorena u tajnoj ustanovi.", 2019, "Misterija/Triler", "King"),
                    ("Uporište", "Postapokaliptični triler o borbi dobra i zla nakon globalne pandemije.", 1978, "Misterija/Triler", "King"),
                    ("Mrtva zona", "Čovjek se budi iz kome sa sposobnošću da vidi budućnost.", 1979, "Misterija/Triler", "King"),
                    ("Ime ruže", "Franjevački redovnik istražuje niz misterioznih smrti u srednjovjekovnoj opatiji.", 1980, "Misterija/Triler", "Eco"),
                    ("Foucaultovo klatno", "Intelektualni triler o tajnim društvima i teorijama zavjere.", 1988, "Misterija/Triler", "Eco"),
                    ("Praško groblje", "Napeta priča o falsifikatima, špijunaži i spletkama u 19. vijeku.", 2010, "Misterija/Triler", "Eco"),
                    ("Snjegović", "Inspektor Harry Hole na tragu serijskog ubice koji se pojavljuje sa prvim snijegom.", 2007, "Misterija/Triler", "Nesbo"),
                    ("Crvendać", "Istraga koja povezuje savremeni Oslo sa tajnama iz Drugog svjetskog rata.", 2000, "Misterija/Triler", "Nesbo"),

                    // Krimi (15 dodatnih)
                    ("Baskervilski pas", "Sherlock Holmes i dr. Watson istražuju porodično prokletstvo u močvarama Devona.", 1902, "Krimi", "Conan Doyle"),
                    ("Grimizna studija", "Prvi slučaj u kojem se upoznaju Sherlock Holmes i dr. John Watson.", 1887, "Krimi", "Conan Doyle"),
                    ("Znak četvorice", "Potraga za zakopanim blagom i tajnim paktom iz Indije.", 1890, "Krimi", "Conan Doyle"),
                    ("Avanture Sherlocka Holmesa", "Zbirka najpoznatijih detektivskih slučajeva iz ulice Baker 221B.", 1892, "Krimi", "Conan Doyle"),
                    ("Dolina straha", "Holmes se sukobljava sa mrežom profesora Moriartyja.", 1915, "Krimi", "Conan Doyle"),
                    ("Memoari Sherlocka Holmesa", "Kultne detektivske priče uključujući 'Posljednji problem'.", 1894, "Krimi", "Conan Doyle"),
                    ("Povratak Sherlocka Holmesa", "Veliki detektiv se vraća u London kako bi riješio nove zagonetke.", 1905, "Krimi", "Conan Doyle"),
                    ("Šišmiš", "Inspektor Harry Hole odlazi u Australiju da pomogne u istrazi ubistva.", 1997, "Krimi", "Nesbo"),
                    ("Žohari", "Napeta kriminalistička istraga u Bangkoku puna korupcije i preokreta.", 1998, "Krimi", "Nesbo"),
                    ("Nemesis", "Pljačka banke u Oslu uvlači Harryja Holea u smrtonosnu igru.", 2002, "Krimi", "Nesbo"),
                    ("Đavolova zvijezda", "Serija zločina u Oslu povezana misterioznim petokrakim dijamantom.", 2003, "Krimi", "Nesbo"),
                    ("Spasitelj", "Zimski krimi triler o plaćenom ubici i tajnama iz prošlosti.", 2005, "Krimi", "Nesbo"),
                    ("Oklopno srce", "Potraga koja vodi od norveških planina do Konga.", 2009, "Krimi", "Nesbo"),
                    ("Policija", "Ubica napada policajce na mjestima starih neriješenih zločina.", 2013, "Krimi", "Nesbo"),
                    ("Nož", "Jedan od najličnijih i najnapetijih slučajeva Harryja Holea.", 2019, "Krimi", "Nesbo"),

                    // Klasična književnost (16 dodatnih)
                    ("Braća Karamazovi", "Monumentalni roman o vjeri, sumnji, slobodnoj volji i oceubistvu.", 1880, "Klasična književnost", "Dostoevski"),
                    ("Idiot", "Priča o knezu Miškinu, dobrom čovjeku u korumpiranom društvu.", 1869, "Klasična književnost", "Dostoevski"),
                    ("Zli dusi", "Politički i psihološki roman o radikalizmu u carskoj Rusiji.", 1872, "Klasična književnost", "Dostoevski"),
                    ("Zapisi iz podzemlja", "Introspektivni monolog otuđenog čovjeka modernog doba.", 1864, "Klasična književnost", "Dostoevski"),
                    ("Kockar", "Roman o strasti, riziku i opsesiji za rulet-stolom.", 1866, "Klasična književnost", "Dostoevski"),
                    ("Rat i mir", "Epska panorama ruskog društva u doba Napoleonovih ratova.", 1869, "Klasična književnost", "Tolstoj"),
                    ("Ana Karenjina", "Klasik o tragičnoj ljubavi, porodici i moralu visokog društva.", 1878, "Klasična književnost", "Tolstoj"),
                    ("Vaskrsenje", "Posljednji veliki roman Lava Tolstoja o moralnom preobražaju.", 1899, "Klasična književnost", "Tolstoj"),
                    ("Smrt Ivana Iljiča", "Snažna pripovijest o suočavanju sa prolaznošću i smislom života.", 1886, "Klasična književnost", "Tolstoj"),
                    ("Proces", "Josef K. biva uhapšen od strane nevidljivog i apsurdnog suda.", 1925, "Klasična književnost", "Kafka"),
                    ("Zamak", "Geometar K. bezuspješno pokušava doprijeti do vlasti u selu pod zamkom.", 1926, "Klasična književnost", "Kafka"),
                    ("Preobražaj", "Gregor Samsa se jednog jutra budi pretvoren u ogromnog insekta.", 1915, "Klasična književnost", "Kafka"),
                    ("Kralj Edip", "Remek-djelo antičke tragedije o sudbini i spoznaji istine.", 1800, "Klasična književnost", "Atinski"),
                    ("Hamlet", "Tragedija danskog kraljevića o osveti, sumnji i ljudskoj prirodi.", 1800, "Klasična književnost", "Shakespeare"),
                    ("Magbet", "Dramatična priča o ambiciji, moći i moralnom padu.", 1800, "Klasična književnost", "Shakespeare"),
                    ("Kralj Lir", "Tragedija o starom kralju, nezahvalnosti i porodičnom razdoru.", 1800, "Klasična književnost", "Shakespeare"),

                    // Poezija (15 dodatnih)
                    ("Kameni spavač", "Vrhunsko djelo bosanskohercegovačke poezije inspirisano natpisima sa stećaka.", 1966, "Poezija", "Dizdar"),
                    ("Modra rijeka", "Zbirka poezije o prolaznosti, granici svjetova i ljudskom trajanju.", 1971, "Poezija", "Dizdar"),
                    ("Kolobari", "Poetski ciklusi o čovjeku, zemlji i vječnim pitanjima.", 1958, "Poezija", "Dizdar"),
                    ("Vidovopoljska noć", "Rana poetska zbirka Maka Dizdara.", 1936, "Poezija", "Dizdar"),
                    ("Emina i druge pjesme", "Antologijska zbirka ljubavne i zavičajne lirike.", 1911, "Poezija", "Šantić"),
                    ("Ostajte ovdje", "Rodoljubiva i socijalna poezija posvećena ljudima i zavičaju.", 1908, "Poezija", "Šantić"),
                    ("Veče na školju", "Lirske pjesme o prirodi, čežnji i tihim ljudskim patnjama.", 1914, "Poezija", "Šantić"),
                    ("Pod starim mostom", "Pjesme o Mostaru, Neretvi i prolaznosti mladosti.", 1918, "Poezija", "Šantić"),
                    ("Ex Ponto", "Lirsko-filozofska proza u stihu o samoći i duhovnim nemirima.", 1918, "Poezija", "Andrić"),
                    ("Nemiri", "Poetski zapisi Ive Andrića o čovjeku pred historijom i prirodom.", 1920, "Poezija", "Andrić"),
                    ("Balade Petrice Kerempuha", "Remek-djelo kajkavske poezije o stoljetnoj patnji naroda.", 1936, "Poezija", "Krleža"),
                    ("Pjesme u tmini", "Ekspresionistička poezija o ratu i sumraku epohe.", 1937, "Poezija", "Krleža"),
                    ("Simfonije", "Rane lirske kompozicije u stihu.", 1917, "Poezija", "Krleža"),
                    ("Soneti", "Bezvremenska zbirka od 154 soneta o ljubavi, ljepoti i vremenu.", 1800, "Poezija", "Shakespeare"),
                    ("Saputnici", "Refleksivni poetski zapisi i lirske meditacije.", 1913, "Poezija", "Sekulić"),

                    // Ljubavni roman (15 dodatnih)
                    ("Ponos i predrasude", "Bezvremenska priča o Elizabeth Bennet i gospodinu Darcyju.", 1813, "Ljubavni roman", "Austen"),
                    ("Razum i osjećaji", "Sudbina sestara Dashwood između razbora i romantične strasti.", 1811, "Ljubavni roman", "Austen"),
                    ("Ema", "Duhovita priča o mladoj ženi koja pokušava spajati parove u svom okruženju.", 1815, "Ljubavni roman", "Austen"),
                    ("Pod tuđim uticajem", "Priča o drugoj prilici za ljubav nakon godina razdvojenosti.", 1817, "Ljubavni roman", "Austen"),
                    ("Mansfield Park", "Roman o odrastanju, društvenim odnosima i postojanoj ljubavi.", 1814, "Ljubavni roman", "Austen"),
                    ("Nepodnošljiva lakoća postojanja", "Ljubavna i filozofska priča o Tomašu i Terezi u Pragu.", 1984, "Ljubavni roman", "Kundera"),
                    ("Knjiga smijeha i zaborava", "Preplitanje ljubavnih priča, sjećanja i melanholije.", 1979, "Ljubavni roman", "Kundera"),
                    ("Besmrtnost", "Roman o ljubavi, gestama i želji da se ostavi trag u vremenu.", 1990, "Ljubavni roman", "Kundera"),
                    ("Ljubav u doba kolere", "Pedeset godina čekanja na ljubav između Florentina Arize i Fermine Daze.", 1985, "Ljubavni roman", "Marquez"),
                    ("O ljubavi i drugim demonima", "Poetska priča o zabranjenoj ljubavi u kolonijalnoj Kartageni.", 1994, "Ljubavni roman", "Marquez"),
                    ("Norveška šuma", "Nostalgična priča o prvoj ljubavi, gubitku i odrastanju u Tokiju.", 1987, "Ljubavni roman", "Murakami"),
                    ("Južno od granice, zapadno od sunca", "Susret sa ljubavlju iz mladosti mijenja miran porodični život.", 1992, "Ljubavni roman", "Murakami"),
                    ("Sputnik ljubav", "Priča o neuzvraćenoj ljubavi i usamljenosti između Japana i Grčke.", 1999, "Ljubavni roman", "Murakami"),
                    ("Zbogom oružje", "Tragična ljubavna priča američkog bolničara i engleske bolničarke u ratu.", 1929, "Ljubavni roman", "Hemingway"),
                    ("Tri ratna druga", "Dirljiva priča o prijateljstvu i ljubavi u poslijeratnoj Njemačkoj.", 1936, "Ljubavni roman", "Remarque"),

                    // Istorija (15 dodatnih)
                    ("Sapiens: Kratka istorija čovječanstva", "Pregled razvoja ljudske vrste od kamenog doba do 21. vijeka.", 2011, "Istorija", "Harari"),
                    ("Homo Deus: Kratka istorija sutrašnjice", "Istraživanje budućnosti čovječanstva, tehnologije i podataka.", 2015, "Istorija", "Harari"),
                    ("21 lekcija za 21. vijek", "Analiza ključnih društvenih, tehnoloških i političkih izazova današnjice.", 2018, "Istorija", "Harari"),
                    ("Nexus: Kratka istorija informacijskih mreža", "Kako su informacijske mreže oblikovale ljudska društva kroz vijekove.", 2024, "Istorija", "Harari"),
                    ("Omerpaša Latas", "Historijska hronika o dolasku Omerpaše Latasa u Bosnu polovinom 19. vijeka.", 1976, "Istorija", "Andrić"),
                    ("Kuća na osami", "Pripovijesti koje oživljavaju duh prošlih vremena i sarajevskih mahala.", 1976, "Istorija", "Andrić"),
                    ("Kataloniji u čast", "Svjedočanstvo o Španskom građanskom ratu i istorijskim previranjima.", 1938, "Istorija", "Orwell"),
                    ("Na zapadu ništa novo", "Potresna hronika generacije mladića u rovovima Prvog svjetskog rata.", 1929, "Istorija", "Remarque"),
                    ("Trijumfalna kapija", "Sudbina izbjeglica u Parizu uoči izbijanja Drugog svjetskog rata.", 1945, "Istorija", "Remarque"),
                    ("Doba života i doba smrti", "Historijski roman o ratnim razaranjima i moralnim izborima.", 1954, "Istorija", "Remarque"),
                    ("Crni obelisk", "Slika Njemačke u doba velike inflacije dvadesetih godina.", 1956, "Istorija", "Remarque"),
                    ("Noć u Lisabonu", "Priča o bijegu kroz Evropu na pragu velikog istorijskog sukoba.", 1962, "Istorija", "Remarque"),
                    ("Ratnici podzemlja", "Historijske pripovijesti o starim gradovima i tvrđavama.", 1967, "Istorija", "Sijarić"),
                    ("Mojkovačka bitka", "Epski prikaz istorijskih događaja i ljudskih sudbina na Balkanu.", 1968, "Istorija", "Sijarić"),
                    ("Stoljeće promjena", "Eseji i zapisi o istorijskim prekretnicama modernog doba.", 2012, "Istorija", "Harari"),

                    // Biografija (15 dodatnih)
                    ("Steve Jobs", "Sveobuhvatna biografija vizionara i suosnivača kompanije Apple.", 2011, "Biografija", "Isaacson"),
                    ("Einstein: Njegov život i univerzum", "Biografija velikog fizičara koji je promijenio poimanje prostora i vremena.", 2007, "Biografija", "Isaacson"),
                    ("Leonardo da Vinci", "Portret renesansnog genija koji je spojio umjetnost i nauku.", 2017, "Biografija", "Isaacson"),
                    ("Benjamin Franklin: Jedan američki život", "Životopis naučnika, diplomate i jednog od utemeljitelja moderne demokratije.", 2003, "Biografija", "Isaacson"),
                    ("Inovatori", "Biografska povjest ljudi koji su stvorili računar i internet.", 2014, "Biografija", "Isaacson"),
                    ("Razbijačica koda", "Biografija nobelovke Jennifer Doudna i revolucije u genetici.", 2021, "Biografija", "Isaacson"),
                    ("Sjećanja", "Autobiografski zapisi Meše Selimovića o životu, književnosti i prijateljima.", 1976, "Biografija", "Selimović"),
                    ("Rani jadi", "Autobiografski intonirane priče o djetinjstvu i odrastanju.", 1970, "Biografija", "Kiš"),
                    ("Peščanik", "Rekonstrukcija očevog života kroz pisma, dokumente i sjećanja.", 1972, "Biografija", "Kiš"),
                    ("Knjiga mojih života", "Istinite životne priče od Sarajeva do Chicaga.", 2013, "Biografija", "Hemon"),
                    ("Pomični praznik", "Memoari Ernesta Hemingwaya o mladim godinama u Parizu dvadesetih.", 1964, "Biografija", "Hemingway"),
                    ("Pisma ocu", "Duboko lični autobiografski zapis o porodičnim odnosima.", 1919, "Biografija", "Kafka"),
                    ("Život da se ispriča", "Autobiografija Gabriela Garcije Marqueza o mladosti i pisanju.", 2002, "Biografija", "Marquez"),
                    ("O čemu govorim kad govorim o trčanju", "Memoari o pisanju romana, disciplini i trčanju maratona.", 2007, "Biografija", "Murakami"),
                    ("Moj zanat", "Biografski i esejistički zapisi o životnom putu pisca.", 1945, "Biografija", "Sekulić"),

                    // Filozofija (15 dodatnih)
                    ("Stranac", "Klasik egzistencijalizma o Mersaultu i apsurdu ljudske egzistencije.", 1942, "Filozofija", "Camus"),
                    ("Kuga", "Alegorijski roman o solidarnosti, odgovornosti i borbi protiv zla.", 1947, "Filozofija", "Camus"),
                    ("Mit o Sizifu", "Filozofski esej o apsurdu i smislu ljudskog nastojanja.", 1942, "Filozofija", "Camus"),
                    ("Pobunjeni čovjek", "Filozofska studija o pobuni, slobodi i granicama moći.", 1951, "Filozofija", "Camus"),
                    ("Pad", "Filozofski monolog bivšeg pariškog advokata u Amsterdamu.", 1956, "Filozofija", "Camus"),
                    ("Tako je govorio Zaratustra", "Poetsko-filozofsko djelo o prevrednovanju vrijednosti i samoprevazilaženju.", 1883, "Filozofija", "Nietzsche"),
                    ("S one strane dobra i zla", "Kritika dogmatske filozofije i analiza morala.", 1886, "Filozofija", "Nietzsche"),
                    ("Genealogija morala", "Tri rasprave o porijeklu moralnih pojmova.", 1887, "Filozofija", "Nietzsche"),
                    ("Vesela nauka", "Filozofski aforizmi o umjetnosti, nauci i potvrđivanju života.", 1882, "Filozofija", "Nietzsche"),
                    ("Sumrak idola", "Oštra filozofska refleksija o kulturi i savremenom društvu.", 1889, "Filozofija", "Nietzsche"),
                    ("Država", "Platonov dijalog o pravednosti, idealnom uređenju i alegoriji pećine.", 1800, "Filozofija", "Atinski"),
                    ("Odbrana Sokratova", "Sokratov govor pred atinskim sudom o potrazi za mudrošću i istinom.", 1800, "Filozofija", "Atinski"),
                    ("Gozba", "Čuveni filozofski dijalog o prirodi ljubavi i ljepote.", 1800, "Filozofija", "Atinski"),
                    ("Fedon", "Filozofski razgovor o besmrtnosti duše i smislu filozofije.", 1800, "Filozofija", "Atinski"),
                    ("Za i protiv Vuka", "Esejističko-filozofska studija o jeziku, tradiciji i reformi.", 1967, "Filozofija", "Selimović"),

                    // Savremena književnost (16 dodatnih)
                    ("Sto godina samoće", "Saga o porodici Buendia u mitskom gradu Macondu.", 1967, "Savremena književnost", "Marquez"),
                    ("Pukovniku nema ko da piše", "Priča o starom pukovniku i njegovom dostojanstvenom čekanju.", 1961, "Savremena književnost", "Marquez"),
                    ("Hronika najavljene smrti", "Rekonstrukcija događaja u malom gradu u kojem su svi znali šta slijedi.", 1981, "Savremena književnost", "Marquez"),
                    ("Jesen patrijarha", "Poetska vizija usamljenosti apsolutne moći.", 1975, "Savremena književnost", "Marquez"),
                    ("Kafka na obali", "Magični realizam u savremenom Japanu kroz dvije paralelne priče.", 2002, "Savremena književnost", "Murakami"),
                    ("1Q84", "Složena savremena distopija i ljubavna priča u paralelnoj stvarnosti.", 2009, "Savremena književnost", "Murakami"),
                    ("Ljetopis ptice navijalice", "Potraga za nestalom suprugom otkriva skriveni svijet ispod Tokija.", 1994, "Savremena književnost", "Murakami"),
                    ("Bezbojni Tsukuru Tazaki", "Priča o prijateljstvu, odbacivanju i suočavanju sa prošlošću.", 2013, "Savremena književnost", "Murakami"),
                    ("Projekat Lazarus", "Savremeni roman koji spaja Sarajevo i američki Srednji zapad.", 2008, "Savremena književnost", "Hemon"),
                    ("Čovjek odnikud", "Priča o Jozefu Proneku, emigrantu između dva svijeta.", 2002, "Savremena književnost", "Hemon"),
                    ("Pitanje Bruna", "Zbirka priča o sjećanju, identitetu i istorijskim lomovima.", 2000, "Savremena književnost", "Hemon"),
                    ("Što pepeo govori", "Savremeni roman o mudrosti, sumnji i susretu kultura.", 2016, "Savremena književnost", "Karahasan"),
                    ("Sara i Serafina", "Priča o udvostručavanju identiteta u opsjednutom gradu.", 1999, "Savremena književnost", "Karahasan"),
                    ("Noćno vijeće", "Savremeni roman o suočavanju sa mračnim naslijeđem devedesetih.", 2005, "Savremena književnost", "Karahasan"),
                    ("Šala", "Roman o mladenačkoj šali koja mijenja čitav ljudski život.", 1967, "Savremena književnost", "Kundera"),
                    ("Starac i more", "Bezvremenska priča o starom ribaru Santiagu i njegovoj borbi sa pučinom.", 1952, "Savremena književnost", "Hemingway")
                };

                var preporuceniNaslovi = new HashSet<string>
                {
                    "Derviš i smrt",
                    "Harry Potter i Kamen mudraca",
                    "1984",
                    "Besnilo",
                    "Zločin i kazna",
                    "Dina",
                    "Gospodar prstenova: Družina prstena",
                    "Sto godina samoće",
                    "Ime ruže",
                    "Sapiens: Kratka istorija čovječanstva"
                };

                foreach (var kd in knjigeDef)
                {
                    var zanrId = zanrMap[kd.ZanrNaziv];
                    var knjiga = context.Knjigas.FirstOrDefault(k => k.Naziv == kd.Naziv && k.IsDeleted != true);
                    if (knjiga == null)
                    {
                        int kolicina = kd.Naziv == "Carrie" ? 0 : (5 + Math.Abs(kd.Naziv.GetHashCode()) % 12);
                        knjiga = new Knjiga
                        {
                            Naziv = kd.Naziv,
                            KratkiOpis = kd.KratkiOpis,
                            GodinaIzdanja = kd.GodinaIzdanja,
                            ZanrId = zanrId,
                            Kolicina = kolicina,
                            Dostupna = kolicina > 0,
                            KnjigaDana = kd.Naziv == "Na Drini ćuprija",
                            Preporuceno = preporuceniNaslovi.Contains(kd.Naziv),
                            IsDeleted = false
                        };
                        context.Knjigas.Add(knjiga);
                        context.SaveChanges();
                    }

                    var autor = kd.Naziv == "Antigona" || kd.Naziv == "Kralj Edip"
                        ? PronadjiAutora("Atinski", "Sofokle")
                        : (kd.AutorPrezime == "Atinski"
                            ? PronadjiAutora("Atinski", "Platon")
                            : PronadjiAutora(kd.AutorPrezime));

                    if (!context.KnjigaAutors.Any(ka => ka.KnjigaId == knjiga.KnjigaId && ka.AutorId == autor.AutorId))
                    {
                        context.KnjigaAutors.Add(new KnjigaAutor
                        {
                            KnjigaId = knjiga.KnjigaId,
                            AutorId = autor.AutorId
                        });
                    }
                }
                context.SaveChanges();

                // --- 7. Korisnici (20 korisnika: 1 Admin + 19 čitalaca) i KorisnikUloga ---
                string saltAdmin = GenerateSalt();
                string hashAdmin = GenerateHash(saltAdmin, "admin");

                string saltKorisnik = GenerateSalt();
                string hashKorisnik = GenerateHash(saltKorisnik, "korisnik");

                var korisniciDef = new (string Ime, string Prezime, string KorisnickoIme, string Email, string Telefon, bool JeAdmin)[]
                {
                    ("Admin", "Admin", "admin", "admin@ebiblioteka.ba", "061-111-111", true),
                    ("Korisnik", "Korisnik", "korisnik", "korisnik@ebiblioteka.ba", "062-222-222", false),
                    ("Alen", "Alenović", "alen", "alen@ebiblioteka.ba", "063-333-333", false),
                    ("Željko", "Željković", "zeljko", "zeljko@ebiblioteka.ba", "064-444-444", false),
                    ("Lejla", "Lejlić", "lejla", "lejla@ebiblioteka.ba", "065-555-555", false),
                    ("Mirza", "Mirzić", "mirza", "mirza@ebiblioteka.ba", "066-666-666", false),
                    ("Amina", "Hadžić", "amina", "amina@ebiblioteka.ba", "061-201-101", false),
                    ("Tarik", "Kovačević", "tarik", "tarik@ebiblioteka.ba", "061-202-102", false),
                    ("Sara", "Delić", "sara", "sara@ebiblioteka.ba", "061-203-103", false),
                    ("Haris", "begović", "haris", "haris@ebiblioteka.ba", "061-204-104", false),
                    ("Emina", "Mujić", "emina", "emina@ebiblioteka.ba", "061-205-105", false),
                    ("Dino", "Bašić", "dino", "dino@ebiblioteka.ba", "061-206-106", false),
                    ("Maja", "Babić", "maja", "maja@ebiblioteka.ba", "061-207-107", false),
                    ("Adnan", "Softić", "adnan", "adnan@ebiblioteka.ba", "061-208-108", false),
                    ("Belma", "Karić", "belma", "belma@ebiblioteka.ba", "061-209-109", false),
                    ("Kenan", "Hodžić", "kenan", "kenan@ebiblioteka.ba", "061-210-110", false),
                    ("Lamija", "Avdić", "lamija", "lamija@ebiblioteka.ba", "061-211-111", false),
                    ("Nedim", "Imamović", "nedim", "nedim@ebiblioteka.ba", "061-212-112", false),
                    ("Ajla", "Spahić", "ajla", "ajla@ebiblioteka.ba", "061-213-113", false),
                    ("Eldar", "Halilović", "eldar", "eldar@ebiblioteka.ba", "061-214-114", false)
                };

                foreach (var kd in korisniciDef)
                {
                    var korisnik = context.Korisniks.FirstOrDefault(k => k.KorisnickoIme == kd.KorisnickoIme);
                    if (korisnik == null)
                    {
                        korisnik = new Korisnik
                        {
                            Ime = kd.Ime,
                            Prezime = char.ToUpper(kd.Prezime[0]) + kd.Prezime.Substring(1),
                            KorisnickoIme = kd.KorisnickoIme,
                            Email = kd.Email,
                            LozinkaHash = kd.JeAdmin ? hashAdmin : hashKorisnik,
                            LozinkaSalt = kd.JeAdmin ? saltAdmin : saltKorisnik,
                            Telefon = kd.Telefon,
                            IsBanned = false
                        };
                        context.Korisniks.Add(korisnik);
                        context.SaveChanges();
                    }

                    int targetUlogaId = kd.JeAdmin ? adminUloga.UlogaId : korisnikUloga.UlogaId;
                    if (!context.KorisnikUlogas.Any(ku => ku.KorisnikId == korisnik.KorisnikId && ku.UlogaId == targetUlogaId))
                    {
                        context.KorisnikUlogas.Add(new KorisnikUloga
                        {
                            KorisnikId = korisnik.KorisnikId,
                            UlogaId = targetUlogaId
                        });
                    }
                }
                context.SaveChanges();

                var citaoci = context.Korisniks
                    .Where(k => k.KorisnickoIme != "admin")
                    .OrderBy(k => k.KorisnikId)
                    .ToList();

                var sveKnjige = context.Knjigas
                    .OrderBy(k => k.KnjigaId)
                    .ToList();

                var knjigePoZanru = sveKnjige
                    .Where(k => k.ZanrId.HasValue)
                    .GroupBy(k => k.ZanrId!.Value)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.KnjigaId).ToList());

                // --- 8. Članarine (za sve čitaoce + historijske uplate po mjesecima za izvještaje) ---
                if (context.Clanarinas.Count() < 35)
                {
                    var noveClanarine = new List<Clanarina>();
                    for (int i = 0; i < citaoci.Count; i++)
                    {
                        var citalac = citaoci[i];
                        var tipAktivna = tipoviClanarine[i % tipoviClanarine.Count];
                        bool aktivna = i % 5 != 4;
                        var datumUplate = aktivna ? now.AddDays(-(10 + (i * 4) % 50)) : now.AddDays(-(120 + i * 7));
                        var datumIsteka = datumUplate.AddMonths(tipAktivna.VrijemeTrajanja);

                        if (!context.Clanarinas.Any(c => c.KorisnikId == citalac.KorisnikId))
                        {
                            noveClanarine.Add(new Clanarina
                            {
                                KorisnikId = citalac.KorisnikId,
                                TipClanarineId = tipAktivna.TipClanarineId,
                                StatusClanarine = datumIsteka > now,
                                DatumUplate = datumUplate,
                                DatumIsteka = datumIsteka
                            });
                        }

                        // Dodatne historijske članarine kroz posljednjih 12 mjeseci za mjesečne izvještaje
                        int mjeseciUnazad = (i % 12) + 1;
                        var tipHist = tipoviClanarine[(i + 1) % tipoviClanarine.Count];
                        var histUplata = now.AddMonths(-mjeseciUnazad).AddDays(-(i % 10));
                        noveClanarine.Add(new Clanarina
                        {
                            KorisnikId = citalac.KorisnikId,
                            TipClanarineId = tipHist.TipClanarineId,
                            StatusClanarine = false,
                            DatumUplate = histUplata,
                            DatumIsteka = histUplata.AddMonths(tipHist.VrijemeTrajanja)
                        });
                    }
                    context.Clanarinas.AddRange(noveClanarine);
                    context.SaveChanges();
                }

                // --- 9. Rezervacije knjiga (~500 rezervacija grupiranih po čitalačkim afinitetima za Recommender sistem) ---
                if (context.Rezervacijas.Count() < 300)
                {
                    // Svaki korisnik ima primarne žanrove kako bi Matrix Factorization prepoznao jasne klastere ukusa
                    var afinitetiPoKorisniku = new Dictionary<string, string[]>
                    {
                        // Klaster 1: Naučna fantastika i Fantazija
                        ["korisnik"] = new[] { "Naučna fantastika", "Fantazija", "Misterija/Triler" },
                        ["amina"]    = new[] { "Naučna fantastika", "Fantazija", "Savremena književnost" },
                        ["tarik"]    = new[] { "Naučna fantastika", "Fantazija", "Istorija" },
                        ["haris"]    = new[] { "Fantazija", "Naučna fantastika", "Dječja književnost" },
                        ["kenan"]    = new[] { "Naučna fantastika", "Fantazija", "Filozofija" },

                        // Klaster 2: Klasična književnost, Drama i Filozofija
                        ["zeljko"]   = new[] { "Klasična književnost", "Drama", "Filozofija" },
                        ["alen"]     = new[] { "Klasična književnost", "Filozofija", "Savremena književnost" },
                        ["adnan"]    = new[] { "Klasična književnost", "Drama", "Istorija" },
                        ["nedim"]    = new[] { "Filozofija", "Klasična književnost", "Drama" },
                        ["eldar"]    = new[] { "Klasična književnost", "Filozofija", "Poezija" },

                        // Klaster 3: Misterija/Triler i Krimi
                        ["mirza"]    = new[] { "Misterija/Triler", "Krimi", "Savremena književnost" },
                        ["sara"]     = new[] { "Krimi", "Misterija/Triler", "Drama" },
                        ["dino"]     = new[] { "Misterija/Triler", "Krimi", "Naučna fantastika" },
                        ["belma"]    = new[] { "Krimi", "Misterija/Triler", "Ljubavni roman" },

                        // Klaster 4: Savremena književnost, Ljubavni roman i Poezija
                        ["lejla"]    = new[] { "Savremena književnost", "Ljubavni roman", "Poezija" },
                        ["emina"]    = new[] { "Ljubavni roman", "Savremena književnost", "Drama" },
                        ["maja"]     = new[] { "Savremena književnost", "Poezija", "Ljubavni roman" },
                        ["lamija"]   = new[] { "Ljubavni roman", "Poezija", "Dječja književnost" },

                        // Klaster 5: Istorija, Biografija i Dječja književnost
                        ["ajla"]     = new[] { "Istorija", "Biografija", "Dječja književnost" }
                    };

                    var postojeceRezParovi = context.Rezervacijas
                        .Where(r => r.KorisnikId.HasValue && r.KnjigaId.HasValue)
                        .Select(r => new { KorisnikId = r.KorisnikId!.Value, KnjigaId = r.KnjigaId!.Value })
                        .AsEnumerable()
                        .Select(x => (x.KorisnikId, x.KnjigaId))
                        .ToHashSet();

                    var noveRezervacije = new List<Rezervacija>();

                    for (int uIdx = 0; uIdx < citaoci.Count; uIdx++)
                    {
                        var citalac = citaoci[uIdx];
                        if (!afinitetiPoKorisniku.TryGetValue(citalac.KorisnickoIme, out var omiljeniZanrovi))
                        {
                            omiljeniZanrovi = new[] { "Klasična književnost", "Savremena književnost", "Naučna fantastika" };
                        }

                        var odabraneKnjigeZaKorisnika = new List<Knjiga>();

                        // Primarni žanr: korisnik "korisnik" uzima prvih 9 knjiga iz žanra dok ostali iz istog klastera uzimaju 13,
                        // tako da Matrix Factorization ima snažno preklapanje i jasne kandidate za preporuku!
                        var primarniZanrId = zanrMap[omiljeniZanrovi[0]];
                        if (knjigePoZanru.TryGetValue(primarniZanrId, out var primarneKnjige))
                        {
                            int brojIzPrimarnog = citalac.KorisnickoIme == "korisnik" ? 9 : 13;
                            int offset = (uIdx % 3);
                            odabraneKnjigeZaKorisnika.AddRange(
                                primarneKnjige.Skip(offset).Take(brojIzPrimarnog)
                                    .Concat(primarneKnjige.Take(Math.Max(0, brojIzPrimarnog - (primarneKnjige.Count - offset))))
                                    .DistinctBy(k => k.KnjigaId));
                        }

                        // Sekundarni žanr: 8-11 knjiga
                        var sekundarniZanrId = zanrMap[omiljeniZanrovi[1]];
                        if (knjigePoZanru.TryGetValue(sekundarniZanrId, out var sekundarneKnjige))
                        {
                            int brojIzSekundarnog = citalac.KorisnickoIme == "korisnik" ? 8 : 11;
                            int offset = (uIdx % 4);
                            odabraneKnjigeZaKorisnika.AddRange(
                                sekundarneKnjige.Skip(offset).Take(brojIzSekundarnog)
                                    .Concat(sekundarneKnjige.Take(4))
                                    .DistinctBy(k => k.KnjigaId));
                        }

                        // Tercijarni žanr: 6 knjiga
                        var tercijarniZanrId = zanrMap[omiljeniZanrovi[2]];
                        if (knjigePoZanru.TryGetValue(tercijarniZanrId, out var tercijarneKnjige))
                        {
                            odabraneKnjigeZaKorisnika.AddRange(
                                tercijarneKnjige.Skip(uIdx % 5).Take(6));
                        }

                        odabraneKnjigeZaKorisnika = odabraneKnjigeZaKorisnika
                            .DistinctBy(k => k.KnjigaId)
                            .ToList();

                        for (int bIdx = 0; bIdx < odabraneKnjigeZaKorisnika.Count; bIdx++)
                        {
                            var knjiga = odabraneKnjigeZaKorisnika[bIdx];
                            if (postojeceRezParovi.Contains((citalac.KorisnikId, knjiga.KnjigaId)))
                            {
                                continue;
                            }

                            // Rasporedi datume kroz proteklih 6 mjeseci + nekoliko aktivnih/na čekanju
                            int daniOffset = -((uIdx * 9 + bIdx * 7) % 175) + 5;
                            var datumRez = now.AddDays(daniOffset);
                            var datumVracanja = datumRez.AddDays(14);

                            bool? odobrena;
                            if (daniOffset > 0)
                            {
                                odobrena = (bIdx % 3 == 0) ? null : true;
                            }
                            else if ((uIdx + bIdx) % 14 == 0)
                            {
                                odobrena = false;
                            }
                            else
                            {
                                odobrena = true;
                            }

                            noveRezervacije.Add(new Rezervacija
                            {
                                KorisnikId = citalac.KorisnikId,
                                KnjigaId = knjiga.KnjigaId,
                                DatumRezervacije = datumRez,
                                DatumVracanja = odobrena == false ? null : datumVracanja,
                                Odobrena = odobrena
                            });

                            postojeceRezParovi.Add((citalac.KorisnikId, knjiga.KnjigaId));
                        }
                    }

                    context.Rezervacijas.AddRange(noveRezervacije);
                    context.SaveChanges();
                }

                // --- 10. Recenzije (~280 recenzija za Random Forest klasifikaciju odobravanja) ---
                if (context.Recenzijas.Count() < 150)
                {
                    var pozitivniOpisi = new (int Ocjena, string Opis)[]
                    {
                        (5, "Izvanredno književno djelo koje ostavlja snažan utisak dugo nakon čitanja. Topla preporuka svima!"),
                        (5, "Remek-djelo svjetske književnosti sa duboko razrađenim likovima i nezaboravnom atmosferom."),
                        (5, "Fantastična knjiga! Stil pisanja je tečan, a priča drži pažnju od prve do posljednje stranice."),
                        (5, "Jedna od najboljih knjiga koje sam pročitao u posljednjih nekoliko godina, obavezno štivo."),
                        (5, "Autor maestralno spaja filozofske teme i napetu radnju u cjelinu koja oduševljava čitaoca."),
                        (4, "Vrlo kvalitetan i zanimljiv roman sa odličnim dijalozima i uvjerljivim razvojem glavnih likova."),
                        (4, "Dobra i poučna knjiga koja na sjajan način prikazuje duh vremena i ljudske dileme."),
                        (4, "Preporučujem ovu knjigu svim ljubiteljima žanra, radnja je dinamična i puna neočekivanih obrta."),
                        (4, "Uživao sam u čitanju, opisi prostora i psihologija likova su urađeni na vrhunskom nivou."),
                        (4, "Odlična knjiga za opuštanje i razmišljanje, sigurno ću potražiti i ostala djela ovog autora."),
                        (3, "Solidna i korektna knjiga. Početak je pomalo spor, ali završnica u potpunosti opravdava čitanje."),
                        (3, "Zanimljiva ideja i dobar stil pisanja, iako su pojedini dijelovi radnje mogli biti sažetiji."),
                        (2, "Iako je osnovna tema romana vrlo interesantna, tempo pripovijedanja u drugom dijelu mi nije odgovarao.")
                    };

                    var negativniOpisi = new (int Ocjena, string Opis)[]
                    {
                        (1, "asdasd"),
                        (1, "bezveze glupost ne citajte ovo"),
                        (1, "spam 12345 test"),
                        (1, "uzasno smece od knjige gubitak vremena"),
                        (1, "..."),
                        (1, "ne valja nista dosadno skroz"),
                        (2, "lose bez ikakvog smisla glupost"),
                        (1, "najgora knjiga ikad napisana fuj"),
                        (2, "test recenzija 123"),
                        (1, "blablabla bezveze tekst")
                    };

                    var postojeciRecParovi = context.Recenzijas
                        .Where(r => r.KorisnikId.HasValue && r.KnjigaId.HasValue)
                        .Select(r => new { KorisnikId = r.KorisnikId!.Value, KnjigaId = r.KnjigaId!.Value })
                        .AsEnumerable()
                        .Select(x => (x.KorisnikId, x.KnjigaId))
                        .ToHashSet();

                    var noveRecenzije = new List<Recenzija>();
                    int recCounter = 0;

                    for (int uIdx = 0; uIdx < citaoci.Count; uIdx++)
                    {
                        var citalac = citaoci[uIdx];
                        // Svaki čitalac ostavlja 15 recenzija na različitim knjigama (ukupno ~285 recenzija)
                        for (int j = 0; j < 15; j++)
                        {
                            var knjiga = sveKnjige[(uIdx * 11 + j * 13) % sveKnjige.Count];
                            if (postojeciRecParovi.Contains((citalac.KorisnikId, knjiga.KnjigaId)))
                            {
                                continue;
                            }

                            recCounter++;
                            int ocjena;
                            string opis;
                            bool? odobrena;

                            if (recCounter % 10 == 0)
                            {
                                // Na čekanju (Odobrena = null) - konstruktivna recenzija koju RF preporučuje za odobravanje
                                var uzorak = pozitivniOpisi[recCounter % pozitivniOpisi.Length];
                                ocjena = uzorak.Ocjena;
                                opis = uzorak.Opis;
                                odobrena = null;
                            }
                            else if (recCounter % 10 == 5)
                            {
                                // Na čekanju (Odobrena = null) - spam/nekvalitetna recenzija koju RF preporučuje za odbijanje
                                var uzorak = negativniOpisi[recCounter % negativniOpisi.Length];
                                ocjena = uzorak.Ocjena;
                                opis = uzorak.Opis;
                                odobrena = null;
                            }
                            else if (recCounter % 4 == 0)
                            {
                                // Odbijena recenzija (Odobrena = false) - trening primjer za negativnu klasu
                                var uzorak = negativniOpisi[recCounter % negativniOpisi.Length];
                                ocjena = uzorak.Ocjena;
                                opis = uzorak.Opis;
                                odobrena = false;
                            }
                            else
                            {
                                // Odobrena recenzija (Odobrena = true) - trening primjer za pozitivnu klasu
                                var uzorak = pozitivniOpisi[recCounter % pozitivniOpisi.Length];
                                ocjena = uzorak.Ocjena;
                                opis = uzorak.Opis;
                                odobrena = true;
                            }

                            noveRecenzije.Add(new Recenzija
                            {
                                KorisnikId = citalac.KorisnikId,
                                KnjigaId = knjiga.KnjigaId,
                                Ocjena = ocjena,
                                Opis = opis,
                                Odobrena = odobrena,
                                DatumRecenzije = now.AddDays(-((recCounter * 3) % 150))
                            });

                            postojeciRecParovi.Add((citalac.KorisnikId, knjiga.KnjigaId));
                        }
                    }

                    context.Recenzijas.AddRange(noveRecenzije);
                    context.SaveChanges();
                }

                // --- 11. KorisnikIzabranaKnjiga (~60 zapisa) ---
                if (context.KorisnikIzabranaKnjigas.Count() < 40)
                {
                    var noveIzabrane = new List<KorisnikIzabranaKnjiga>();
                    for (int uIdx = 0; uIdx < citaoci.Count; uIdx++)
                    {
                        var citalac = citaoci[uIdx];
                        for (int j = 0; j < 3; j++)
                        {
                            var knjiga = sveKnjige[(uIdx * 7 + j * 19) % sveKnjige.Count];
                            var datumRez = now.AddDays(-(uIdx * 2 + j * 3));
                            noveIzabrane.Add(new KorisnikIzabranaKnjiga
                            {
                                KorisnikId = citalac.KorisnikId,
                                KnjigaId = knjiga.KnjigaId,
                                IsChecked = (j % 2 == 0),
                                DatumRezervacije = datumRez,
                                DatumVracanja = datumRez.AddDays(14)
                            });
                        }
                    }
                    context.KorisnikIzabranaKnjigas.AddRange(noveIzabrane);
                    context.SaveChanges();
                }

                // --- 12. Historijski termini u čitaonicama (prošlih 14 dana za Random Forest predikciju potražnje) ---
                // Napomena: Današnje i buduće termine (danas do danas + 7 dana) automatski generiše
                // pozadinski servis KreirajTerminServis (ITerminServis.GenerisiTermine), a ProvjeriJeLiTerminProsaoServis
                // označava prošle termine. Ovdje dodajemo isključivo historijske termine (datum < danas) sa realnim
                // obrascem zauzetosti kako bi Random Forest model imao trening podatke za predikciju potražnje.
                if (context.Termins.Count(t => t.JeProsao && t.JeRezervisan == true) < 150)
                {
                    var danas = DateOnly.FromDateTime(DateTime.Today);
                    var pocetniDatum = danas.AddDays(-14);
                    var danStart = new TimeOnly(8, 0);
                    var danEnd = new TimeOnly(20, 0);

                    var postojeciHistTermini = context.Termins
                        .Where(t => t.Datum >= pocetniDatum && t.Datum < danas)
                        .ToList()
                        .GroupBy(t => (t.CitaonicaId ?? 0, t.Datum, t.Start))
                        .ToDictionary(g => g.Key, g => g.First());

                    var noviTermini = new List<Termin>();
                    int slotCounter = 0;

                    for (int cIdx = 0; cIdx < sveCitaonice.Count; cIdx++)
                    {
                        var citaonica = sveCitaonice[cIdx];
                        for (var datum = pocetniDatum; datum < danas; datum = datum.AddDays(1))
                        {
                            bool jeVikend = datum.DayOfWeek == DayOfWeek.Saturday || datum.DayOfWeek == DayOfWeek.Sunday;

                            for (var pocetak = danStart; pocetak < danEnd; pocetak = pocetak.AddMinutes(30))
                            {
                                slotCounter++;
                                var kraj = pocetak.AddMinutes(30);
                                float sat = pocetak.Hour + (pocetak.Minute / 60f);

                                // Modeliranje realne potražnje po dobu dana i danu u sedmici:
                                // - Visoka potražnja: radni dani 10:00 - 16:00 (~85% zauzeto u historiji)
                                // - Srednja potražnja: radni dani 09:00 - 10:00 i 16:00 - 18:00, te vikend 11:00 - 15:00 (~50% zauzeto)
                                // - Niska potražnja: rano ujutro 08:00 - 09:00, navečer 18:00 - 20:00 i vikend van špice (~10% zauzeto)
                                bool visokaZona = !jeVikend && sat >= 10.0f && sat < 16.0f;
                                bool srednjaZona = (!jeVikend && ((sat >= 9.0f && sat < 10.0f) || (sat >= 16.0f && sat < 18.0f)))
                                                   || (jeVikend && sat >= 11.0f && sat < 15.0f);

                                int mod = (slotCounter + datum.DayNumber + cIdx) % 20;
                                bool jeRezervisan;
                                if (visokaZona)
                                {
                                    jeRezervisan = mod < 17; // 85% zauzeto
                                }
                                else if (srednjaZona)
                                {
                                    jeRezervisan = mod < 10; // 50% zauzeto
                                }
                                else
                                {
                                    jeRezervisan = mod < 2;  // 10% zauzeto
                                }

                                int? korisnikId = jeRezervisan
                                    ? citaoci[(slotCounter + datum.DayNumber) % citaoci.Count].KorisnikId
                                    : null;

                                if (postojeciHistTermini.TryGetValue((citaonica.CitaonicaId, datum, pocetak), out var postojeci))
                                {
                                    postojeci.JeProsao = true;
                                    if (postojeci.JeRezervisan != true && jeRezervisan)
                                    {
                                        postojeci.JeRezervisan = true;
                                        postojeci.KorisnikId = korisnikId;
                                    }
                                }
                                else
                                {
                                    noviTermini.Add(new Termin
                                    {
                                        CitaonicaId = citaonica.CitaonicaId,
                                        Datum = datum,
                                        Start = pocetak,
                                        Kraj = kraj,
                                        JeProsao = true,
                                        JeRezervisan = jeRezervisan,
                                        KorisnikId = korisnikId
                                    });
                                }
                            }
                        }
                    }

                    if (noviTermini.Count > 0)
                    {
                        context.Termins.AddRange(noviTermini);
                    }
                    context.SaveChanges();
                }

                Console.WriteLine("Seed completed successfully!");
            }
        }

        private static string GenerateSalt()
        {
            var byteArray = RNGCryptoServiceProvider.GetBytes(16);
            return Convert.ToBase64String(byteArray);
        }

        private static string GenerateHash(string salt, string password)
        {
            byte[] src = Convert.FromBase64String(salt);
            byte[] bytes = Encoding.Unicode.GetBytes(password);
            byte[] dst = new byte[src.Length + bytes.Length];

            Buffer.BlockCopy(src, 0, dst, 0, src.Length);
            Buffer.BlockCopy(bytes, 0, dst, src.Length, bytes.Length);

            HashAlgorithm algorithm = HashAlgorithm.Create("SHA1")!;
            byte[] inArray = algorithm.ComputeHash(dst);
            return Convert.ToBase64String(inArray);
        }
    }
}
