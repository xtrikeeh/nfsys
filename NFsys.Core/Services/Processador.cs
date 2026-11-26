using NFsys.Core.Models;
using System.Globalization;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace NFsys.Core.Services
{
    public class Processador
    {
        public string SerieBuscada { get; set; } = "65";
        private readonly string _pastaResultados = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "NFsys",
            "Resultados");

        public List<NotaFiscal> Processar(string competencia)
        {
            competencia = competencia?.Trim() ?? "";

            if (!DateTime.TryParseExact(
                competencia,
                "yyyy-MM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _))
            {
                throw new Exception("Erro: competência inválida. Certifique-se de utilizar o formato AAAA-MM.");
            }

            string pastaXml = @"C:\XmlNfce";

            if (!Directory.Exists(pastaXml))
            {
                throw new Exception($"Erro: a pasta '{pastaXml}' não foi encontrada.");
            }

            string[] notasFiscais;

            try
            {
                notasFiscais = Directory.GetFiles(pastaXml, "*.xml")
                    .Where(arquivo =>
                    {
                        string nomeArquivo = Path.GetFileName(arquivo);
                        if (nomeArquivo.Length < 44)
                        {
                            return false;
                        }

                        string chaveAcesso = nomeArquivo.Substring(0, 44);
                        return chaveAcesso.Substring(20, 2) == SerieBuscada;
                    })
                    .ToArray();
            }
            catch (Exception)
            {
                throw new Exception($"Erro ao ler a pasta '{pastaXml}'.");
            }

            XNamespace namespaceSefaz = "http://www.portalfiscal.inf.br/nfe";
            List<NotaFiscal> nfEncontradas = new List<NotaFiscal>();

            foreach (var arquivoNotaFiscal in notasFiscais)
            {
                try
                {
                    XDocument xmlNf = XDocument.Load(arquivoNotaFiscal);

                    if (xmlNf.Descendants(namespaceSefaz + "cStat").FirstOrDefault()?.Value != "100")
                    {
                        continue;
                    }

                    var tagIde = xmlNf.Descendants(namespaceSefaz + "ide").FirstOrDefault();
                    var tagMod = tagIde.Element(namespaceSefaz + "mod").Value;

                    if (tagMod != SerieBuscada)
                    {
                        continue;
                    }

                    var tagDhEmi = tagIde.Element(namespaceSefaz + "dhEmi").Value.Substring(0, 7);

                    if (competencia == tagDhEmi)
                    {
                        var tagDest = xmlNf.Descendants(namespaceSefaz + "dest").FirstOrDefault();

                        if (tagDest != null)
                        {
                            var tagCpf = tagDest.Element(namespaceSefaz + "CPF");
                            var tagCnpj = tagDest.Element(namespaceSefaz + "CNPJ");

                            if (tagCpf != null || tagCnpj != null)
                            {
                                continue;
                            }
                        }

                        var tagInfNFe = xmlNf.Descendants(namespaceSefaz + "infNFe").FirstOrDefault();
                        var chaveNf = tagInfNFe.Attribute("Id").Value.Replace("NFe", "");

                        var competencia_formatada = $"{tagDhEmi.Substring(5, 2)}-{tagDhEmi.Substring(0,4)}";

                        var dadosExtraidos = new NotaFiscal
                        {
                            chave = chaveNf,
                            serie = tagMod,
                            competencia = competencia_formatada
                        };

                        nfEncontradas.Add(dadosExtraidos);
                    }
                }
                catch (Exception)
                {
                    continue;
                }
            }

            return nfEncontradas;
        }

        public bool Salvar(List<NotaFiscal> notasFiscais, string competencia)
        {
            if (notasFiscais.Count == 0)
            {
                return false;
            }

            CriarPastaResultados();

            var opcoesJson = new JsonSerializerOptions { WriteIndented = true };
            string arquivoJson = JsonSerializer.Serialize(notasFiscais, opcoesJson);

            string mes = competencia.Substring(5, 2);
            string ano = competencia.Substring(0, 4);

            string caminhoArquivo = Path.Combine(_pastaResultados, $"{mes}{ano}.txt");
            File.WriteAllText(caminhoArquivo, arquivoJson);

            return true;
        }

        public string CriarPastaResultados()
        {
            Directory.CreateDirectory(_pastaResultados);
            return _pastaResultados;
        }

        public string ObterCaminhoArquivo(string competencia)
        {
            competencia = competencia?.Trim() ?? "";
            string mes = competencia.Substring(5, 2);
            string ano = competencia.Substring(0, 4);

            return Path.Combine(_pastaResultados, $"{mes}{ano}.txt");
        }
    }
}