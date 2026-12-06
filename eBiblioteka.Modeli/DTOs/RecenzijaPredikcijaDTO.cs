using System;

namespace eBiblioteka.Modeli.DTOs
{
    public class RecenzijaPredikcijaDTO
    {
        public int? RecenzijaId { get; set; }

        public bool PreporucenoOdobrenje { get; set; }

        public float VjerovatnocaOdobrenja { get; set; }

        public float Score { get; set; }
    }
}
