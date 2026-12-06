namespace eBiblioteka.Servisi.MLModels
{
    public class RecenzijaTrainingRow
    {
        public float Ocjena { get; set; }

        public float DuzinaOpisa { get; set; }

        public float BrojRijeci { get; set; }

        public string Opis { get; set; } = string.Empty;

        public bool Label { get; set; }
    }
}
