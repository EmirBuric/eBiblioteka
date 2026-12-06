using Microsoft.ML.Data;

namespace eBiblioteka.Servisi.MLModels
{
    public class KnjigaInteraction
    {
        [KeyType(count: 100)]
        public uint KorisnikId { get; set; }

        [KeyType(count: 100)]
        public uint KnjigaId { get; set; }

        public float Label { get; set; }
    }
}
