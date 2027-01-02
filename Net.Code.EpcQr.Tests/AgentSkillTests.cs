using System.Text.Json;
using CoCreative.DocSite;

namespace Net.Code.EpcQr.Tests;

/// <summary>
/// The agent skill is generated from <c>docs/FOR_AGENTS.md</c> by CoCreative.DocSite (<c>agentGuide</c> in
/// <c>docs/site.json</c>) and checked in. These tests fail when it is out of date.
/// </summary>
public sealed class AgentSkillTests
{
    private const string SkillPath = "plugins/netepc/skills/netepc/SKILL.md";
    private const string RegenerateCommand = "dotnet run --project Net.Code.EpcQr.Site -- docs --skill " + SkillPath;

    [Test]
    public async Task The_skill_is_up_to_date()
    {
        var outOfDate = AgentGuide.OutOfDate(Repository.Docs, Path.Combine(Repository.Root, SkillPath));

        await Assert.That(outOfDate).IsEmpty().Because($"the skill is out of date. Regenerate it with: {RegenerateCommand}");
    }

    [Test]
    public async Task The_plugin_has_the_name_of_the_repository_and_no_version()
    {
        using var plugin = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repository.Root, "plugins", "netepc", ".claude-plugin", "plugin.json")));

        await Assert.That(plugin.RootElement.GetProperty("name").GetString()).IsEqualTo("netepc");

        // Without a version, Claude Code takes the commit as the version, so every commit is an update.
        await Assert.That(plugin.RootElement.TryGetProperty("version", out _)).IsFalse();
    }
}
