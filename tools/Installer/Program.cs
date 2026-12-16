// Installs a staged All The Commands package into a LocalExile root using LECE's WaypointModInstaller
// (the same code path Waypoint uses): server half -> Mods/Binaries/<id>/, client half -> Client/Mods/<id>/.
//
// Usage: atc-install <packageDir> <localExileRoot> [--audit-only] [--allow-raw-access]
// The client half reads and writes game memory (mod.json rawAccess); the install asks before granting that, unless
// --allow-raw-access says yes up front.

using LocalExile.Client.Waypoint;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: atc-install <packageDir> <localExileRoot> [--audit-only] [--allow-raw-access]");
    return 2;
}

string packageDir = Path.GetFullPath(args[0]);
string root = Path.GetFullPath(args[1]);
bool auditOnly = args.Contains("--audit-only");
// An audit installs nothing: it checks the package as an allowed install would see it.
bool allowRaw = args.Contains("--allow-raw-access") || auditOnly || AskRawAccess();

var installer = new WaypointModInstaller();
var options = new InstallOptions { EnableOnInstall = true, AllowRawAccess = allowRaw };

InstallAuditReport report = auditOnly
    ? installer.AuditPackage(packageDir, root, options)
    : installer.Install(packageDir, root, options);

Console.WriteLine(report.ToHumanReadableSummary());
return report.Succeeded ? 0 : 1;

static bool AskRawAccess()
{
    Console.Write("All The Commands' client half reads and writes game memory (raw access). Allow it? [y/N] ");
    return Console.ReadLine()?.Trim().Equals("y", StringComparison.OrdinalIgnoreCase) == true;
}
