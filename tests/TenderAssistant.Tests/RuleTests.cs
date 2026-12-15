using TenderAssistant.Core.Checks;
using TenderAssistant.Core.Models;
using TenderAssistant.Core.Rules;
using Xunit;

namespace TenderAssistant.Tests;

public class RuleTests
{
    private static readonly TenderRules R = new(RuleSet.LoadDefault());

    [Theory]
    // G.O.66: V ≤ 50 L, IV ≤ 1 Cr, III ≤ 4 Cr ... amount exactly on a limit = lower band
    [InlineData(GoType.GO66, 5000000, "V and above")]
    [InlineData(GoType.GO66, 5000001, "IV and above")]
    [InlineData(GoType.GO66, 10000000, "IV and above")]
    [InlineData(GoType.GO66, 10800000, "III and above")]
    [InlineData(GoType.GO66, 350000000, "Special Class")]
    // G.O.94: V ≤ 10 L, IV 10–50 L, III 50 L–1 Cr, II 1–2 Cr, I 2–10 Cr
    [InlineData(GoType.GO94, 1000000, "V and above")]
    [InlineData(GoType.GO94, 7400000, "III and above")]
    [InlineData(GoType.GO94, 10000000, "III and above")]
    [InlineData(GoType.GO94, 10800000, "II and above")]
    [InlineData(GoType.GO94, 150000000, "Special Class")]
    public void ClassFromSanctionAmount(GoType go, long amount, string expected) =>
        Assert.Equal(expected, R.ClassFor(go, amount));

    [Fact]
    public void Formulas_27_189()
    {
        decimal ecv = 8814586m; int period = 6;
        Assert.Equal(88146m, R.Emd(ecv));
        Assert.Equal(4407293m, R.Solvency(ecv, period));
        Assert.Equal(8814586m, R.SimilarWorks(ecv, period));
        Assert.Equal(6657m, R.MinQuantityRequired(6657m, period));
    }

    [Fact]
    public void EmdExemptOnlyForReservedUpTo1Cr()
    {
        Assert.True(R.EmdExempted("Construction of compound wall (Reserved for SC community)", 5909074m));
        Assert.False(R.EmdExempted("Construction of compound wall", 5909074m));
        Assert.False(R.EmdExempted("CC road (Reserved for SC community)", 10000001m));
    }

    [Theory]
    [InlineData("Recarpeting of BT road at Kapra", "BT road")]
    [InlineData("Laying of CC road in Ward 13 Vampuguda", "CC road")]
    [InlineData("Construction of Box drain at Uppal", "Box drain")]
    [InlineData("Construction of community hall at Boduppal", "Building works")]
    [InlineData("Development of park with gym equipment", "Civil works/ Parks/ Gym equipments")]
    [InlineData("Development of sports infrastructure at Rayancha", "Civil works")]
    public void SubWorkFromName(string name, string expected) => Assert.Equal(expected, R.SubWork(name));

    [Fact]
    public void NameOfProject()
    {
        Assert.Equal("Sports infrastructure/Civil works", R.NameOfProject(GoType.GO94, "Development of sports infrastructure at TKP"));
        Assert.Equal("Civil works", R.NameOfProject(GoType.GO66, "Development of sports infrastructure at TKP"));
        Assert.Equal("Box Drain", R.NameOfProject(GoType.GO94, "Construction of box drain"));
    }

    [Theory]
    [InlineData("Ghatkesar", "Ghatkesar")]
    [InlineData("Kapra", "Kapra")]
    [InlineData("Boduppal", "Uppal")]
    [InlineData("Nacharam", "Uppal")]
    [InlineData(null, "Uppal")]
    public void MandalRule(string? circle, string expected) => Assert.Equal(expected, R.Mandal(circle));

    [Fact]
    public void AssemblyRule()
    {
        Assert.Equal("Uppal", R.Assembly("Boduppal"));
        Assert.Null(R.Assembly("Alwal"));
    }

    [Theory]
    [InlineData("Fixed Volleyball Poles of 7'1'' height", "Fixed Volleyball Poles of 7 ft 1 inch height")]
    [InlineData("Decolam Board of Size 4\" x 4\"(ELEC-1.4.2)", "Decolam Board of Size 4 inch x 4 inch(ELEC-1.4.2)")]
    [InlineData("LED lumens >= 100 lm/W and < 5%", "LED lumens not less than 100 lm/W and less than 5%")]
    [InlineData("power factor ≥ 0.95", "power factor not less than 0.95")]
    [InlineData("as per IS – 513 ‘D’ quality", "as per IS - 513 D quality")]
    public void PortalSafeText(string input, string expected) => Assert.Equal(expected, R.PortalSafe(input));

    [Theory]
    [InlineData("... (Slab (150MM THICK))", 0.15)]
    [InlineData("(Roof Slab 100mm Thick (Bathrooms))", 0.1)]
    [InlineData("using 20mm size graded metal", null)]
    public void SlabThickness(string text, double? expected) =>
        Assert.Equal(expected is null ? null : (decimal?)expected.Value, MinQuantityProposer.ThicknessMetres(text));

    [Theory]
    [InlineData("RCC M- 20 Design mix", 20)]
    [InlineData("Ready Mix Concrete M 30 as per IS-4926", 30)]
    [InlineData("using 20mm size graded machine crushed", null)]
    public void ConcreteGrade(string text, int? expected) => Assert.Equal(expected, MinQuantityProposer.Grade(text));
}
