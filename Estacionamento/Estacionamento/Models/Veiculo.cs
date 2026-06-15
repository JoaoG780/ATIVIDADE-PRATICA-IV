using Estacionamento.Enums;

namespace Estacionamento.Models
{

    public abstract class Veiculo
    {
        public int         Id          { get; set; }
        public string      Placa       { get; set; } = string.Empty;
        public string      Modelo      { get; set; } = string.Empty;
        public string      Cor         { get; set; } = string.Empty;
        public TipoVeiculo Tipo        { get; set; }
        public DateTime    CriadoEm   { get; set; } = DateTime.Now;


        public abstract decimal ValorHora { get; }

        public abstract decimal CalcularValor(DateTime entrada, DateTime saida);

        protected static int CalcularHorasCobraveis(TimeSpan permanencia)
        {
            if (permanencia.TotalMinutes <= 15)
                return 0;

            int horasInteiras = (int)permanencia.TotalHours;
            int minutosRestantes = permanencia.Minutes;

            return minutosRestantes > 30 ? horasInteiras + 1 : horasInteiras;
        }

        public override string ToString() =>
            $"[{Tipo}] {Placa} – {Modelo} ({Cor})";
    }
}
