using Net.Code.Barcodes;
using Net.Code.EpcQr.Playground;

namespace Net.Code.EpcQr.Tests;

public sealed class PlaygroundTests
{
    [Test]
    public async Task The_example_makes_a_code()
    {
        var (code, errors) = new PaymentInput().Make();
        await Assert.That(errors).IsEmpty();
        await Assert.That(Decoder.Read(code!).Text).EndsWith("EUR121.00\n\n+++090/9337/55493+++");
    }

    [Test]
    public async Task Another_reference_is_a_message_and_a_comma_is_a_point()
    {
        var (code, _) = new PaymentInput { Reference = "Invoice 7", Amount = "12,5" }.Make();
        await Assert.That(Decoder.Read(code!).Text).EndsWith("EUR12.50\n\n\nInvoice 7");
    }

    [Test]
    public async Task Every_wrong_field_is_reported()
    {
        var (code, errors) = new PaymentInput { Iban = "BE72", Bic = "GKCC", Amount = "1.000,50" }.Make();
        await Assert.That(code).IsNull();
        await Assert.That(errors.Count).IsEqualTo(3);
    }
}
