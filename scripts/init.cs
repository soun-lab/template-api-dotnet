#:property PublishAot=false
// Prepara um repositório criado a partir do template de API .NET: troca os marcadores (nome do repositório,
// namespace e solução, serviço do Cloud Run, título da API), renomeia pastas e arquivos e apaga o que só serve
// ao template (este script e o template.yml).
//
// Roda com o SDK do .NET 10, igual em Windows, macOS e Linux. Na raiz do repositório novo:
//   dotnet run scripts/init.cs                     (pergunta cada valor)
//   dotnet run scripts/init.cs -- --yes --repo meu-produto-api --name MeuProduto \
//     --service meu-produto-api --title "Meu Produto API" --codeowner @usuario
using System.Text;
using System.Text.RegularExpressions;

var root = FindRoot();
const string Solution = "TemplateApi.slnx";

// Ordem importa: o mais longo antes do que está contido nele.
(string Key, string Marker)[] markers =
[
    ("repo", "template-api-dotnet"),
    ("name", "TemplateApi"),
    ("service", "template-api"),
    ("title", "Template API"),
];

string[] templateOnly = ["scripts/init.cs", ".github/workflows/template.yml"];
var skipDirs = new HashSet<string> { ".git", "bin", "obj", "node_modules", ".vs", ".idea", "TestResults" };
var binary = new Regex(@"\.(png|jpe?g|gif|webp|ico|ttf|otf|woff2?|zip|dll|exe|pdb)$", RegexOptions.IgnoreCase);

var rules = new Dictionary<string, (Regex Regex, string Hint)>
{
    ["repo"] = (new(@"^[A-Za-z0-9._-]+$"), "letras, números, ponto, hífen ou sublinhado"),
    ["name"] = (new(@"^[A-Z][A-Za-z0-9]{1,39}$"), "PascalCase, sem espaço nem ponto (vira o namespace: MeuProduto.Api)"),
    ["service"] = (new(@"^[a-z]([a-z0-9-]{0,38}[a-z0-9])?$"), "minúsculas, números e hífen, até 40 caracteres (HOM ganha -homolog)"),
    ["title"] = (new(@"^\S.{0,49}$"), "até 50 caracteres"),
    ["codeowner"] = (new(@"^$|^@[A-Za-z0-9-]+(/[A-Za-z0-9_.-]+)?$"), "@usuario ou @org/time, ou vazio"),
};

var options = ParseArgs(args);

if (!File.Exists(Path.Combine(root, Solution)))
    Fail($"Não achei {Solution} na raiz. O init já rodou?");

Console.WriteLine("Init do template de API .NET. Enter aceita o valor entre colchetes.\n");

var repo = Ask("repo", "Nome do repositório", Path.GetFileName(root));
var name = Ask("name", "Nome do produto em PascalCase (namespace e solução)", PascalCase(repo));
var service = Ask("service", "Serviço do Cloud Run e imagem (DEV; HOM e PROD ganham -homolog e -prod)", ServiceName(repo));
var title = Ask("title", "Título da API (OpenAPI e README)", $"{Words(name)} API");
var codeowner = Ask("codeowner", "Dono do código no GitHub (@usuario ou @org/time; vazio = depois)", "");

var values = new Dictionary<string, string> { ["repo"] = repo, ["name"] = name, ["service"] = service, ["title"] = title };

var changed = ReplaceMarkers(values);
var renamed = RenamePaths(root, "TemplateApi", name);
SetCodeowner(codeowner);

foreach (var rel in templateOnly)
{
    var file = Path.Combine(root, rel);
    if (File.Exists(file)) File.Delete(file);
}
var scripts = Path.Combine(root, "scripts");
if (Directory.Exists(scripts) && !Directory.EnumerateFileSystemEntries(scripts).Any())
    Directory.Delete(scripts);

Console.WriteLine($"\n✔ {changed} arquivos atualizados e {renamed} caminhos renomeados. Solução: {name}.slnx");
Console.WriteLine("\nPróximos passos (detalhes no README):");
Console.WriteLine($"  1. dotnet build {name}.slnx && dotnet test {name}.slnx  (o build regenera openapi/{name}.Api.json)");
Console.WriteLine("  2. Commit, push no main e crie as branches develop e release a partir dele.");
Console.WriteLine("  3. Variáveis GCP_PROJECT_DEV/_HOM/_PROD e secrets: scripts/cadastrar-secrets.sh do soun-lab/.github.");
return 0;

string Ask(string key, string label, string fallback)
{
    var (regex, hint) = rules[key];
    if (options.TryGetValue(key, out var given))
    {
        if (!regex.IsMatch(given.Trim())) Fail($"Valor inválido para {key}: \"{given}\" ({hint}).");
        return given.Trim();
    }
    if (options.ContainsKey("yes"))
    {
        if (!regex.IsMatch(fallback)) Fail($"Valor padrão inválido para {key}: \"{fallback}\" ({hint}). Informe --{key}.");
        return fallback;
    }
    while (true)
    {
        Console.Write(fallback.Length > 0 ? $"{label} [{fallback}]: " : $"{label}: ");
        var line = Console.ReadLine();
        if (line is null) Fail("Entrada terminou antes de todas as respostas.");
        var answer = string.IsNullOrWhiteSpace(line) ? fallback : line!.Trim();
        if (regex.IsMatch(answer)) return answer;
        Console.WriteLine($"  Valor inválido ({hint}). Tente de novo.");
    }
}

int ReplaceMarkers(Dictionary<string, string> values)
{
    var count = 0;
    foreach (var file in TextFiles(root))
    {
        var rel = Path.GetRelativePath(root, file).Replace('\\', '/');
        if (templateOnly.Contains(rel)) continue;
        var before = File.ReadAllText(file);
        if (before.Contains('\0')) continue;
        var after = before;
        foreach (var (key, marker) in markers)
            after = after.Replace(marker, values[key], StringComparison.Ordinal);
        if (rel == "README.md")
            after = Regex.Replace(after, @"<!-- template:inicio -->[\s\S]*?<!-- template:fim -->\n*", "");
        if (after == before) continue;
        File.WriteAllText(file, after, new UTF8Encoding(false));
        count++;
    }
    return count;
}

// Do mais fundo para a raiz, para renomear o conteúdo antes da pasta que o contém.
int RenamePaths(string dir, string marker, string value)
{
    var count = 0;
    foreach (var sub in Directory.GetDirectories(dir))
    {
        if (skipDirs.Contains(Path.GetFileName(sub))) continue;
        count += RenamePaths(sub, marker, value);
    }
    foreach (var entry in Directory.GetFileSystemEntries(dir))
    {
        var fileName = Path.GetFileName(entry);
        if (!fileName.Contains(marker, StringComparison.Ordinal) || skipDirs.Contains(fileName)) continue;
        var target = Path.Combine(dir, fileName.Replace(marker, value, StringComparison.Ordinal));
        if (Directory.Exists(entry)) Directory.Move(entry, target);
        else File.Move(entry, target);
        count++;
    }
    return count;
}

void SetCodeowner(string owner)
{
    if (owner.Length == 0) return;
    var file = Path.Combine(root, ".github", "CODEOWNERS");
    var text = Regex.Replace(File.ReadAllText(file), @"^# \* @.*$", $"* {owner}", RegexOptions.Multiline);
    File.WriteAllText(file, text, new UTF8Encoding(false));
}

IEnumerable<string> TextFiles(string dir)
{
    foreach (var sub in Directory.GetDirectories(dir))
    {
        if (skipDirs.Contains(Path.GetFileName(sub))) continue;
        foreach (var file in TextFiles(sub)) yield return file;
    }
    foreach (var file in Directory.GetFiles(dir))
        if (!binary.IsMatch(file)) yield return file;
}

static Dictionary<string, string> ParseArgs(string[] argv)
{
    var result = new Dictionary<string, string>();
    for (var i = 0; i < argv.Length; i++)
    {
        if (argv[i] is "--yes" or "-y") result["yes"] = "";
        else if (argv[i].StartsWith("--")) result[argv[i][2..]] = i + 1 < argv.Length ? argv[++i] : "";
    }
    return result;
}

// "meu-produto-api" → "MeuProduto" (o sufixo -api sai, porque o projeto já se chama <Nome>.Api).
static string PascalCase(string repo)
{
    var parts = Regex.Split(repo.ToLowerInvariant(), "[^a-z0-9]+").Where(p => p.Length > 0).ToList();
    if (parts.Count > 1 && parts[^1] == "api") parts.RemoveAt(parts.Count - 1);
    var joined = string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    return joined.Length > 0 && char.IsLetter(joined[0]) ? joined : "Produto" + joined;
}

// "meu-produto" → "meu-produto-api"; "meu-produto-api" fica igual.
static string ServiceName(string repo)
{
    var slug = Regex.Replace(repo.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
    return slug.EndsWith("-api") || slug == "api" ? slug : $"{slug}-api";
}

// "MeuProduto" → "Meu Produto".
static string Words(string pascal) => Regex.Replace(pascal, "(?<=[a-z0-9])(?=[A-Z])", " ");

static string FindRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, ".github")))
        dir = dir.Parent;
    return dir?.FullName ?? Directory.GetCurrentDirectory();
}

[System.Diagnostics.CodeAnalysis.DoesNotReturn]
static void Fail(string message)
{
    Console.Error.WriteLine($"\n✖ {message}");
    Environment.Exit(1);
}
