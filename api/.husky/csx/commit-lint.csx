#r "System.Console"
/// <summary>
/// Conventional commits linter
/// https://www.conventionalcommits.org/en/v1.0.0/
/// </summary>
using System;
using System.Collections.Generic;
using System.IO;

private static readonly string[] Types =
[
    "build",
    "feat",
    "ci",
    "chore",
    "docs",
    "fix",
    "perf",
    "refactor",
    "revert",
    "style",
    "test",
];

private static bool IsValidConventionalCommit(string msg)
{
    if (msg.Length is < 1 or > 90)
        return false;
    if (msg.EndsWith('.') || msg.EndsWith(' '))
        return false;

    var matchedType = "";
    foreach (var type in Types)
    {
        if (msg.StartsWith(type, StringComparison.Ordinal))
        {
            matchedType = type;
            break;
        }
    }

    if (matchedType.Length == 0)
        return false;

    var rest = msg[matchedType.Length..];

    // optional scope(s): (scope)
    while (rest.StartsWith('('))
    {
        var close = rest.IndexOf(')');
        if (close <= 1)
            return false;
        rest = rest[(close + 1)..];
    }

    // optional breaking-change bang
    if (rest.StartsWith('!'))
        rest = rest[1..];

    // require ": " then subject of at least 4 chars
    if (!rest.StartsWith(": ", StringComparison.Ordinal))
        return false;

    var subject = rest[2..];
    return subject.Length >= 4;
}

private var msg = File.ReadAllLines(Args[0])[0];

// Git genera estos mensajes en merges; no deben pasar por Conventional Commits.
if (msg.StartsWith("Merge ", StringComparison.Ordinal))
    return 0;

if (IsValidConventionalCommit(msg))
    return 0;

var reasons = new List<string>();

if (string.IsNullOrWhiteSpace(msg))
    reasons.Add("el mensaje está vacío");

if (msg.Length > 90)
    reasons.Add($"tiene {msg.Length} caracteres (máximo 90)");

var startsWithKnownType = false;
foreach (var type in Types)
{
    if (msg.StartsWith(type, StringComparison.Ordinal))
    {
        startsWithKnownType = true;
        break;
    }
}

if (!startsWithKnownType)
    reasons.Add($"debe empezar con uno de: {string.Join(", ", Types)}");

if (!msg.Contains(':'))
{
    reasons.Add("falta el ':' después del tipo (ej: 'feat: subject')");
}
else
{
    var afterColon = msg[(msg.IndexOf(':') + 1)..];
    if (afterColon.Length == 0 || afterColon[0] != ' ')
        reasons.Add("debe haber un espacio después de ':'");

    if (afterColon.TrimStart().Length < 4)
        reasons.Add("el subject debe tener al menos 4 caracteres después de ':'");
}

if (msg.EndsWith('.') || msg.EndsWith(' '))
    reasons.Add("no debe terminar en punto ni en espacio");

if (reasons.Count == 0)
    reasons.Add("no cumple el formato Conventional Commits");

Console.ForegroundColor = ConsoleColor.Red;
Console.WriteLine("Invalid commit message");
Console.ResetColor();
Console.WriteLine($"Message: \"{msg}\"");
Console.WriteLine("Reason:");
foreach (var reason in reasons)
    Console.WriteLine($"  - {reason}");
Console.WriteLine();
Console.WriteLine("Format: <type>(optional-scope): <subject>");
Console.WriteLine("e.g: 'feat(scope): subject' or 'fix: subject'");
Console.ForegroundColor = ConsoleColor.Gray;
Console.WriteLine("more info: https://www.conventionalcommits.org/en/v1.0.0/");

return 1;
