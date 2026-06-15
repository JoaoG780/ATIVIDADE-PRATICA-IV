using Estacionamento.Data;
using Estacionamento.Enums;
using Estacionamento.Models;
using Estacionamento.Repositories;

namespace Estacionamento
{

    internal class Program
    {
        private static readonly VeiculoRepository _veiculoRepo = new();
        private static readonly TicketRepository _ticketRepo = new(_veiculoRepo);

        private const string LINHA = "════════════════════════════════════════════════════";
        private const string LINHA_FN = "────────────────────────────────────────────────────";

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.Title = "Sistema de Estacionamento";

            Cabecalho("INICIALIZANDO SISTEMA");
            Console.Write("  Verificando conexão com banco de dados... ");

            if (!Conexao.TestarConexao(out string msgConexao))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("FALHA");
                Console.ResetColor();
                Console.WriteLine($"\n  {msgConexao}");
                Console.WriteLine("\n  Execute o script scripts/schema.sql antes de iniciar.");
                Console.WriteLine("\n  Pressione qualquer tecla para encerrar...");
                Console.ReadKey();
                return;
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("OK");
            Console.ResetColor();

            MenuPrincipal();
        }

        private static void MenuPrincipal()
        {
            while (true)
            {
                Cabecalho("-------MENU PRINCIPAL--------");
                Console.WriteLine("  [1]  Cadastrar veículo");
                Console.WriteLine("  [2]  Registrar entrada de veículo");
                Console.WriteLine("  [3]  Registrar saída / pagamento");
                Console.WriteLine("  [4]  Listar veículos no pátio");
                Console.WriteLine("  [5]  Consultar veículo por placa");
                Console.WriteLine("  [0]  Sair do sistema");
                Console.WriteLine();
                Console.Write("  Opção: ");

                string? opcao = Console.ReadLine()?.Trim();

                try
                {
                    switch (opcao)
                    {
                        case "1": CadastrarVeiculo(); break;
                        case "2": RegistrarEntrada(); break;
                        case "3": RegistrarSaida(); break;
                        case "4": ListarNoPateo(); break;
                        case "5": ConsultarVeiculo(); break;
                        case "0":
                            Console.WriteLine("\n  Sistema encerrado. Até logo!\n");
                            return;
                        default:
                            Aviso("Opção inválida. Digite um número entre 0 e 5.");
                            break;
                    }
                }
                catch (InvalidOperationException ex)
                {
                    Erro($"Regra de negócio: {ex.Message}");
                }
                catch (ArgumentException ex)
                {
                    Erro($"Dado inválido: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Erro($"Erro inesperado: {ex.Message}");
                    Console.WriteLine($"  {ex.GetType().Name}: {ex.StackTrace}");
                }

                Pausar();
            }
        }

        private static void CadastrarVeiculo()
        {
            Cabecalho("--------CADASTRO DE VEÍCULO---------");

            Console.WriteLine("  Tipo de veículo:");
            Console.WriteLine("  [1] Carro   – R$ 10,00/hora");
            Console.WriteLine("  [2] Moto    – R$  5,00/hora");
            Console.WriteLine("  [3] Caminhão – R$ 18,00/hora + taxa de carga");
            Console.WriteLine();
            int tipoOpcao = LerInteiroNoIntervalo("  Tipo: ", 1, 3);

            string placa = LerTexto("  Placa (ex: ABC1234): ").ToUpper();
            string modelo = LerTexto("  Modelo: ");
            string cor = LerTexto("  Cor: ");

            Veiculo veiculo = tipoOpcao switch
            {
                1 => new Carro(),
                2 => new Moto(),
                3 => CriarCaminhao(),
                _ => throw new InvalidOperationException("Tipo inválido.")
            };

            veiculo.Placa = placa;
            veiculo.Modelo = modelo;
            veiculo.Cor = cor;

            int id = _veiculoRepo.Inserir(veiculo);

            Sucesso($"Veículo cadastrado com sucesso! ID: {id}");
            Console.WriteLine($"  {veiculo}");
        }

        private static void RegistrarEntrada()
        {
            Cabecalho("ENTRADA DE VEÍCULO");

            string placa = LerTexto("  Placa do veículo: ").ToUpper();

            var veiculo = _veiculoRepo.BuscarPorPlaca(placa)
                ?? throw new InvalidOperationException(
                    $"Veículo com placa '{placa}' não encontrado. Cadastre-o primeiro.");

            string vaga = LerTexto("  Número/código da vaga: ").ToUpper();

            var ticket = new Ticket
            {
                VeiculoId = veiculo.Id,
                Veiculo = veiculo,
                NumeroVaga = vaga,
                DataEntrada = DateTime.Now,
                Status = StatusTicket.Aberto
            };

            int ticketId = _ticketRepo.AbrirTicket(ticket);

            Sucesso("Entrada registrada com sucesso!");
            Console.WriteLine();
            ImprimirTicket(ticket, veiculo);
        }

        private static void RegistrarSaida()
        {
            Cabecalho("SAÍDA DE VEÍCULO");

            string placa = LerTexto("  Placa do veículo: ").ToUpper();

            var veiculo = _veiculoRepo.BuscarPorPlaca(placa)
                ?? throw new InvalidOperationException($"Veículo '{placa}' não encontrado.");

            var ticket = _ticketRepo.BuscarTicketAbertoDoVeiculo(veiculo.Id)
                ?? throw new InvalidOperationException(
                    $"Não há ticket aberto para o veículo '{placa}'.");

            ticket.Veiculo = veiculo;

            DateTime saida = DateTime.Now;
            decimal valorTotal = ticket.Fechar(saida);  

            Console.WriteLine();
            ImprimirResumoCobranca(ticket, veiculo, saida);

            if (valorTotal == 0)
            {
                _ticketRepo.FecharTicket(ticket);
                Sucesso("Veículo dentro do período de tolerância (até 15 min). Sem cobrança.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("  Forma de pagamento:");
            Console.WriteLine("  [1] Dinheiro");
            Console.WriteLine("  [2] Cartão");
            int formaPgto = LerInteiroNoIntervalo("  Opção: ", 1, 2);

            Pagamento pagamento;

            if (formaPgto == 1)
            {
                decimal valorRecebido = LerDecimal($"  Valor recebido (mínimo {valorTotal:C}): ");
                pagamento = Pagamento.CriarDinheiro(ticket.Id, valorTotal, valorRecebido);
            }
            else
            {
                pagamento = Pagamento.CriarCartao(ticket.Id, valorTotal);
            }

            _ticketRepo.FecharTicket(ticket);
            _ticketRepo.RegistrarPagamento(pagamento);

            Sucesso("Pagamento registrado com sucesso! Boa viagem!");
            Console.WriteLine($"  {pagamento}");

            if (pagamento.Troco.HasValue && pagamento.Troco > 0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n  *** TROCO A DEVOLVER: {pagamento.Troco:C} ***");
                Console.ResetColor();
            }
        }

        private static void ListarNoPateo()
        {
            Cabecalho("VEÍCULOS NO PÁTIO");

            var abertos = _ticketRepo.ListarAbertos();

            if (abertos.Count == 0)
            {
                Console.WriteLine("  Nenhum veículo no pátio no momento.");
                return;
            }

            Console.WriteLine($"  Total: {abertos.Count} veículo(s)\n");
            Console.WriteLine($"  {"Ticket",-8} {"Placa",-10} {"Tipo",-10} {"Vaga",-8} {"Entrada",-18} {"Tempo"}");
            Console.WriteLine($"  {LINHA_FN}");

            foreach (var t in abertos)
            {
                TimeSpan tempo = DateTime.Now - t.DataEntrada;
                string tempoStr = tempo.TotalHours >= 1
                    ? $"{(int)tempo.TotalHours}h {tempo.Minutes:D2}min"
                    : $"{tempo.Minutes}min";

                Console.WriteLine($"  #{t.Id,-7} {t.Veiculo?.Placa ?? "?",-10} " +
                                  $"{t.Veiculo?.Tipo,-10} {t.NumeroVaga,-8} " +
                                  $"{t.DataEntrada:dd/MM HH:mm,-18} {tempoStr}");
            }
        }

        private static void ConsultarVeiculo()
        {
            Cabecalho("CONSULTAR VEÍCULO");

            string placa = LerTexto("  Placa: ").ToUpper();
            var veiculo = _veiculoRepo.BuscarPorPlaca(placa);

            if (veiculo is null)
            {
                Aviso($"Veículo com placa '{placa}' não encontrado.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine($"  ID       : {veiculo.Id}");
            Console.WriteLine($"  Placa    : {veiculo.Placa}");
            Console.WriteLine($"  Tipo     : {veiculo.Tipo}");
            Console.WriteLine($"  Modelo   : {veiculo.Modelo}");
            Console.WriteLine($"  Cor      : {veiculo.Cor}");
            Console.WriteLine($"  Valor/h  : {veiculo.ValorHora:C}");

            if (veiculo is Caminhao cam)
                Console.WriteLine($"  Taxa carga: {cam.TaxaCarga:C}");

            var ticketAberto = _ticketRepo.BuscarTicketAbertoDoVeiculo(veiculo.Id);
            Console.WriteLine();
            Console.WriteLine(ticketAberto is not null
                ? $"  STATUS: *** NO PÁTIO *** (ticket #{ticketAberto.Id}, vaga {ticketAberto.NumeroVaga})"
                : "  STATUS: Fora do estacionamento");
        }

        private static Caminhao CriarCaminhao()
        {
            decimal taxa = LerDecimal("  Taxa de carga (R$): ");
            return new Caminhao { TaxaCarga = taxa };
        }

        private static string LerTexto(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? valor = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(valor))
                    return valor;
                Aviso("  Este campo não pode estar em branco.");
            }
        }

        private static int LerInteiroNoIntervalo(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int v) && v >= min && v <= max)
                    return v;
                Aviso($"  Digite um número entre {min} e {max}.");
            }
        }

        private static decimal LerDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? entrada = Console.ReadLine()?.Replace(",", ".");
                if (decimal.TryParse(entrada,
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out decimal v) && v >= 0)
                    return v;
                Aviso("  Digite um valor numérico válido (ex: 15,00).");
            }
        }

        private static void Cabecalho(string titulo)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  {LINHA}");
            Console.WriteLine($"   {titulo}");
            Console.WriteLine($"  {LINHA}");
            Console.ResetColor();
            Console.WriteLine();
        }

        private static void Sucesso(string msg)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  ✔  {msg}");
            Console.ResetColor();
        }

        private static void Aviso(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  ⚠  {msg}");
            Console.ResetColor();
        }

        private static void Erro(string msg)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ✖  {msg}");
            Console.ResetColor();
        }

        private static void Pausar()
        {
            Console.WriteLine();
            Console.Write("  Pressione ENTER para continuar...");
            Console.ReadLine();
        }

        private static void ImprimirTicket(Ticket t, Veiculo v)
        {
            Console.WriteLine($"  {LINHA_FN}");
            Console.WriteLine($"   TICKET #{t.Id}");
            Console.WriteLine($"  {LINHA_FN}");
            Console.WriteLine($"  Vaga    : {t.NumeroVaga}");
            Console.WriteLine($"  Veículo : {v}");
            Console.WriteLine($"  Valor/h : {v.ValorHora:C}");
            Console.WriteLine($"  Entrada : {t.DataEntrada:dd/MM/yyyy HH:mm:ss}");
            Console.WriteLine($"  {LINHA_FN}");
            Console.WriteLine($"  Tolerância: até 15 min sem cobrança");
            Console.WriteLine($"  {LINHA_FN}");
        }

        private static void ImprimirResumoCobranca(Ticket t, Veiculo v, DateTime saida)
        {
            TimeSpan perm = saida - t.DataEntrada;

            Console.WriteLine($"  {LINHA_FN}");
            Console.WriteLine($"   RESUMO DA COBRANÇA – Ticket #{t.Id}");
            Console.WriteLine($"  {LINHA_FN}");
            Console.WriteLine($"  Veículo   : {v}");
            Console.WriteLine($"  Entrada   : {t.DataEntrada:dd/MM/yyyy HH:mm}");
            Console.WriteLine($"  Saída     : {saida:dd/MM/yyyy HH:mm}");
            Console.WriteLine($"  Permanência: {(int)perm.TotalHours}h {perm.Minutes:D2}min");
            Console.WriteLine($"  Valor/hora: {v.ValorHora:C}");

            if (v is Caminhao cam && t.ValorTotal > 0)
                Console.WriteLine($"  Taxa carga: {cam.TaxaCarga:C}");

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"  TOTAL     : {t.ValorTotal:C}");
            Console.ResetColor();
            Console.WriteLine($"  {LINHA_FN}");
        }
    }
}
