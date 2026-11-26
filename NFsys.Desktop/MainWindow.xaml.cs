using NFsys.Core.Models;
using NFsys.Core.Services;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace NFsys.Desktop
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly Processador _processador = new Processador();

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void BtnProcessar_Click(object sender, RoutedEventArgs e)
        {
            string mesTexto = TxtMes.Text.Trim();
            string anoTexto = TxtAno.Text.Trim();

            if (!int.TryParse(mesTexto, out int mesNumero) || mesNumero < 1 || mesNumero > 12)
            {
                MessageBox.Show("Erro: informe um mês válido entre 01 e 12.");
                return;
            }

            if (anoTexto.Length != 4 || !int.TryParse(anoTexto, out _) || int.Parse(anoTexto) > DateTime.Now.Year)
            {
                MessageBox.Show("Erro: informe um ano válido com 4 dígitos (ex.: 2026).");
                return;
            }

            string mes = mesNumero.ToString("D2");
            string ano = anoTexto;
            string competencia = $"{ano}-{mes}";

            try
            {
                List<NotaFiscal> notasEncontradas = await Task.Run(() => _processador.Processar(competencia));

                bool salvou = await Task.Run(() => _processador.Salvar(notasEncontradas, competencia));

                if (salvou)
                {
                    string caminhoArquivo = _processador.ObterCaminhoArquivo(competencia);
                    string nomeArquivo = Path.GetFileName(caminhoArquivo);

                    MessageBox.Show($"Processamento finalizado! {notasEncontradas.Count} NFs encontradas. Arquivo '{nomeArquivo}' criado com sucesso!");

                    if (File.Exists(caminhoArquivo))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = caminhoArquivo,
                            UseShellExecute = true
                        });
                    }
                }
                else
                {
                    MessageBox.Show("Processamento finalizado! 0 NFs encontradas.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void TxtLink_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            string pastaResultados = _processador.CriarPastaResultados();

            Process.Start(new ProcessStartInfo
            {
                FileName = pastaResultados,
                UseShellExecute = true
            });
        }
    }
}