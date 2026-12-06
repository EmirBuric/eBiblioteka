using Microsoft.ML.Data;

namespace eBiblioteka.Servisi.MLModels
{
    public class TerminPredictionOutput
    {
        [ColumnName("PredictedLabel")]
        public bool PredictedLabel { get; set; }

        public float Score { get; set; }
    }
}
