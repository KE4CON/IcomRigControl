using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public sealed class HrdProgramsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("hrd-programs-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Add(string exe)
    {
        string path = Path.Combine(_folder, exe);
        File.WriteAllText(path, "");
        return path;
    }

    private static HrdProgram Named(string name) => HrdPrograms.All.Single(p => p.Name == name);

    [Fact]
    public void All_AreTheFiveProgramsHrdLists() => Assert.Equal(
        new[] { "Rig Control", "Logbook", "DM780", "Satellite Tracking", "Rotor Control" },
        HrdPrograms.All.Select(p => p.Name));

    [Fact]
    public void Find_LooksInTheUsualFolder_ForEachProgram()
    {
        string rig = Add("HamRadioDeluxe.exe"), rotor = Add("HRDRotator.exe");
        Assert.Equal(rotor, HrdPrograms.Find(Named("Rotor Control"), "", new[] { rig }));
        Assert.Null(HrdPrograms.Find(Named("Satellite Tracking"), "", new[] { rig })); // not installed
    }

    [Fact]
    public void Find_TakesTheFolder_OrAnyProgramInIt()
    {
        string sat = Add("HRDSatTrack.exe"), log = Add("HRDLogbook.exe");
        var none = Array.Empty<string>();
        Assert.Equal(sat, HrdPrograms.Find(Named("Satellite Tracking"), _folder, none));
        Assert.Equal(sat, HrdPrograms.Find(Named("Satellite Tracking"), log, none));
        Assert.Equal(sat, HrdPrograms.Find(Named("Satellite Tracking"), $"\"{log}\"", none)); // Windows "Copy as path"
    }

    [Fact]
    public void Find_FallsBackToTheUsualFolder_WhenTheSavedPathIsGone()
    {
        string dm = Add("Digital Master.exe");
        Assert.Equal(dm, HrdPrograms.Find(Named("DM780"), Path.Combine(_folder, "gone", "x.exe"), new[] { dm }));
    }

    [Fact]
    public void UsualPlaces_UseHrdsRealFolderAndFileName() => Assert.Contains(
        CompanionLauncher.CandidatePaths(CompanionApp.Hrd),
        p => p.EndsWith(@"\HRD Software LLC\Ham Radio Deluxe\HamRadioDeluxe.exe"));
}
