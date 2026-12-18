// VierAI-fied (AI generated code): one-time first-run settings import from the official QuickSymbols config.
//
// Because this fork uses AssemblyName / InternalName "QuickSymbolsVierAIfied" so Dalamud can install it alongside
// the official QuickSymbols plugin, Dalamud stores its config in QuickSymbolsVierAIfied.json and expects Newtonsoft
// "$type" assembly tags to reference QuickSymbolsVierAIfied. If QuickSymbolsVierAIfied.json does not exist yet and
// the official QuickSymbols.json is present in the same config directory, this copies it once with only the "$type"
// assembly tags rewritten, leaving the official file untouched.
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace QuickSymbols;

internal static class VierAISettingsImport
{
    private const string OfficialConfigFileName = "QuickSymbols.json";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    // Matches Newtonsoft "$type" property values; the assembly part is rewritten only when it is exactly "QuickSymbols".
    private static readonly Regex TypeValueRegex = new(
        @"(?<!\\)(""\$type""\s*:\s*"")([^""\\\r\n]*)("")",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex AssemblyPartRegex = new(
        @",(\s*)QuickSymbols(?=[\],]|$)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static string RewriteAssemblyTags(string json)
    {
        return TypeValueRegex.Replace(json, m => m.Groups[1].Value + AssemblyPartRegex.Replace(m.Groups[2].Value, ",$1QuickSymbolsVierAIfied") + m.Groups[3].Value);
    }

    internal static void TryImportOfficialSettings(IDalamudPluginInterface pluginInterface, IPluginLog log)
    {
        string? tempPath = null;
        var moved = false;

        try
        {
            var dest = pluginInterface.ConfigFile;
            if (dest == null)
            {
                return;
            }

            var destPath = dest.FullName;
            if (string.IsNullOrWhiteSpace(destPath) || File.Exists(destPath))
            {
                return;
            }

            var configDir = dest.DirectoryName;
            if (string.IsNullOrEmpty(configDir))
            {
                return;
            }

            var sourcePath = Path.Combine(configDir, OfficialConfigFileName);
            if (string.Equals(sourcePath, destPath, StringComparison.OrdinalIgnoreCase) || !File.Exists(sourcePath))
            {
                return;
            }

            var sourceText = File.ReadAllText(sourcePath, Encoding.UTF8);
            var rewritten = RewriteAssemblyTags(sourceText);

            tempPath = destPath + ".tmp";
            File.WriteAllText(tempPath, rewritten, Utf8NoBom);
            File.Move(tempPath, destPath, overwrite: false);
            moved = true;

            log.Information("Quick Symbols (VierAI-fied) imported settings from the official QuickSymbols config.");
        }
        catch (IOException ex)
        {
            log.Warning(ex, "Quick Symbols (VierAI-fied) could not import official QuickSymbols settings due to an I/O error.");
        }
        catch (UnauthorizedAccessException ex)
        {
            log.Warning(ex, "Quick Symbols (VierAI-fied) could not import official QuickSymbols settings due to insufficient permissions.");
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Quick Symbols (VierAI-fied) could not import official QuickSymbols settings.");
        }
        finally
        {
            if (!moved && tempPath != null)
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Best-effort temp file cleanup.
                }
            }
        }
    }
}

