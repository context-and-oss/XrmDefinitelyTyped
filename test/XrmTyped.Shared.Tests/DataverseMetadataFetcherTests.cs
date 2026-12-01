using Microsoft.Xrm.Sdk;
using XrmDefinitelyTyped.Core.Domain;
using XrmDefinitelyTyped.Core.Generation;
using XrmDefinitelyTyped.Core.Generation.Generators;
using XrmDefinitelyTyped.Core.Metadata;
using XrmTyped.Shared.Domain;

namespace XrmTyped.Shared.Tests;

public sealed class DataverseMetadataFetcherTests
{
    [Fact]
    public void ParseForm_HeaderOnlyColumnGeneratesAttributeAndControlTypes()
    {
        var form = ParseForm("""
            <form>
              <header>
                <rows><row><cell>
                  <control id="header_statecode" datafieldname="statecode"
                           classid="{3EF39988-22BB-4F0B-BBBE-64B5A3748AEE}" />
                </cell></row></rows>
              </header>
            </form>
            """);
        var entity = new EntityModel(
            1, "Account", "account", "accounts", "accountid",
            [new AttributeModel("StateCode", "statecode", "account_statecode", SpecialAttributeType.OptionSet, [], true, true, true)],
            [],
            [new OptionSetModel("account_statecode", [new OptionModel("Active", 0)])]);

        var file = Assert.Single(new FormGenerator().Generate(
            [form], [entity], new XdtGenerationConfig(new Dictionary<string, IReadOnlyList<string>>(), GenerateMappings: true)));

        Assert.Contains("getAttribute(attributeName: \"statecode\"): Xrm.Attributes.OptionSetAttribute<account_statecode>;", file.Content, StringComparison.Ordinal);
        Assert.Contains("get(name: \"statecode\"): Xrm.Attributes.OptionSetAttribute<account_statecode>;", file.Content, StringComparison.Ordinal);
        Assert.Contains("getControl(controlName: \"header_statecode\"): XDTForm.OptionSetControl<account_statecode>;", file.Content, StringComparison.Ordinal);
        Assert.Contains("get(name: \"header_statecode\"): XDTForm.OptionSetControl<account_statecode>;", file.Content, StringComparison.Ordinal);
        Assert.Contains("\"statecode\": account_statecode;", file.Content, StringComparison.Ordinal);
        Assert.Contains("\"header_statecode\": XDTForm.OptionSetControl<account_statecode>;", file.Content, StringComparison.Ordinal);
        Assert.Empty(form.Tabs);
    }

    [Fact]
    public void ParseForm_PreservesBodyAndBpfControlsWhenAddingHeaderControls()
    {
        var bpfControl = new ControlModel(
            "header_process_name", "name", "4273EDBD-AC1D-40D3-9FB2-095C621B552D",
            CanBeNull: true, IsBusinessProcessFlow: true);
        var form = ParseForm("""
            <form>
              <header>
                <rows><row><cell>
                  <control id="header_name" datafieldname="name"
                           classid="{4273EDBD-AC1D-40D3-9FB2-095C621B552D}" />
                </cell></row></rows>
              </header>
              <tabs><tab name="general"><columns><column><sections><section name="details">
                <rows><row><cell>
                  <control id="name" datafieldname="name"
                           classid="{4273EDBD-AC1D-40D3-9FB2-095C621B552D}" />
                </cell></row></rows>
              </section></sections></column></columns></tab></tabs>
            </form>
            """, bpfControl);

        var file = Assert.Single(new FormGenerator().Generate([form]));

        Assert.Contains("getControl(controlName: \"name\"): Xrm.Controls.StringControl;", file.Content, StringComparison.Ordinal);
        Assert.Contains("getControl(controlName: \"header_name\"): Xrm.Controls.StringControl;", file.Content, StringComparison.Ordinal);
        Assert.Contains("getControl(controlName: \"header_process_name\"): Xrm.Controls.StringControl | null;", file.Content, StringComparison.Ordinal);
        Assert.Single(file.Content.Split('\n'), line => line.Contains("getAttribute(attributeName: \"name\")", StringComparison.Ordinal));
        Assert.Contains("getAttribute(attributeName: \"name\"): Xrm.Attributes.Attribute<string>;", file.Content, StringComparison.Ordinal);
        var section = Assert.Single(Assert.Single(form.Tabs).Sections);
        Assert.Equal("name", Assert.Single(section.Controls).Id);
    }

    [Theory]
    [InlineData("<form/>")]
    [InlineData("<form><header/></form>")]
    public void ParseForm_MissingOrEmptyHeaderPreservesBpfControls(string xml)
    {
        var bpfControl = new ControlModel(
            "header_process_name", "name", "4273EDBD-AC1D-40D3-9FB2-095C621B552D",
            CanBeNull: true, IsBusinessProcessFlow: true);

        var form = ParseForm(xml, bpfControl);

        Assert.Equal(bpfControl, Assert.Single(form.AdditionalControls!));
        Assert.Empty(form.Tabs);
    }

    private static FormModel ParseForm(string xml, params ControlModel[] bpfControls)
    {
        var entity = new Entity("systemform", Guid.NewGuid())
        {
            ["objecttypecode"] = "account",
            ["name"] = "Information",
            ["type"] = new OptionSetValue((int)FormType.Main),
            ["formxml"] = xml,
        };
        var controlsByEntity = new Dictionary<string, IReadOnlyList<ControlModel>>
        {
            ["account"] = bpfControls,
        };

        return DataverseMetadataFetcher.ParseForm(entity, controlsByEntity, new Dictionary<string, string>());
    }
}
