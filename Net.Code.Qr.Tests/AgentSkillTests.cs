using System.Text.Json;
using CoCreative.DocSite;

namespace Net.Code.Qr.Tests;

/// <summary>
/// The agent skill is generated from <c>docs/FOR_AGENTS.md</c> by CoCreative.DocSite (<c>agentGuide</c> in
/// <c>docs/site.json</c>) and checked in. These tests fail when it is out of date.
/// </summary>
public sealed class AgentSkillTests
{
    private const string SkillPath = "plugins/netqr/skills/netqr/SKILL.md";
    private const string RegenerateCommand = "dotnet run --project Net.Code.Qr.Site -- docs --skill " + SkillPath;

    [Test]
    public async Task The_skill_is_up_to_date()
    {
        var expected = AgentGuide.Skill(Repository.Docs).ReplaceLineEndings("\n");
        var actual = File.ReadAllText(Path.Combine(Repository.Root, SkillPath)).ReplaceLineEndings("\n");

        await Assert.That(expected == actual).IsTrue().Because($"{SkillPath} is out of date. Regenerate it with: {RegenerateCommand}");
    }

    [Test]
    public async Task The_plugin_has_the_name_of_the_repository_and_no_version()
    {
        using var plugin = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repository.Root, "plugins", "netqr", ".claude-plugin", "plugin.json")));

        await Assert.That(plugin.RootElement.GetProperty("name").GetString()).IsEqualTo("netqr");

        // Without a version, Claude Code takes the commit as the version, so every commit is an update.
        await Assert.That(plugin.RootElement.TryGetProperty("version", out _)).IsFalse();
    }
}
