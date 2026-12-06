using System;

namespace eBiblioteka.Modeli.DTOs
{
    public class TerminPredikcijaDTO
    {
        public int TerminId { get; set; }

        public int? CitaonicaId { get; set; }

        public DateOnly Datum { get; set; }

        public TimeOnly Start { get; set; }

        public TimeOnly Kraj { get; set; }

        public bool PredvidjenaZauzetost { get; set; }

        public float VjerovatnocaZauzetosti { get; set; }

        public string NivoPotraznje { get; set; } = string.Empty;
    }
}
