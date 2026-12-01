using System;
using System.Security.Cryptography;
using System.Text;
using FlyingRaijin.Bencode;
using Xunit;
namespace FlyingRaijin.Test.Bencode.Core;

public class BencodeReaderTests
{
    [Fact]
    public void ParsesNestedValuesAndLooksUpDictionaryKeys()
    {
        BencodeDocument document = BencodeReader.Parse(Encoding.ASCII.GetBytes("d4:name5:Alice4:agei31e5:itemsli1e3:twoee"));
        BDictionary root = Assert.IsType<BDictionary>(document.Root);
        Assert.Equal("Alice", Assert.IsType<BString>(root["name"]).Utf8String);
        Assert.Equal(31L, Assert.IsType<BInteger>(root["age"]).Value);
        Assert.Equal(2, Assert.IsType<BList>(root["items"]).Count);
    }

    [Fact]
    public void RetainsBinaryStringsWithoutUtf8Decoding()
    {
        byte[] input = { (byte)'4', (byte)':', 0, 255, 1, 2 };
        BString value = Assert.IsType<BString>(BencodeReader.Parse(input).Root);
        Assert.Equal(new byte[] { 0, 255, 1, 2 }, value.Bytes.ToArray());
    }

    [Fact]
    public void UsesUtf8ByteLengthForStrings()
    {
        BString value = Assert.IsType<BString>(BencodeReader.Parse(Encoding.UTF8.GetBytes("2:é")).Root);
        Assert.Equal("é", value.Utf8String);
    }

    [Fact]
    public void CapturesExactEncodedInfoDictionaryAndComputesHash()
    {
        BencodeDocument document = BencodeReader.Parse(Encoding.ASCII.GetBytes("d4:infod4:name4:testee"));
        byte[] expected = SHA1.HashData(Encoding.ASCII.GetBytes("d4:name4:teste"));
        Assert.True(document.HasInfoDictionary);
        Assert.Equal("d4:name4:teste", Encoding.ASCII.GetString(document.GetEncodedInfoDictionary().Span));
        Assert.Equal(expected, document.ComputeInfoHash());
    }

    [Theory]
    [InlineData("")]
    [InlineData("i01e")]
    [InlineData("i-0e")]
    [InlineData("i1")]
    [InlineData("d1:ae")]
    [InlineData("d1:ai1e")]
    [InlineData("li1e")]
    [InlineData("i1ei2e")]
    [InlineData("03:abc")]
    public void RejectsMalformedOrNonCanonicalInput(string input)
    {
        Assert.Throws<BencodeParseException>(() => BencodeReader.Parse(Encoding.ASCII.GetBytes(input)));
    }

    [Fact]
    public void TryParseReturnsErrorWithoutThrowing()
    {
        bool success = BencodeReader.TryParse(Encoding.ASCII.GetBytes("i-e"), out BencodeDocument document, out BencodeParseException error);
        Assert.False(success);
        Assert.Null(document);
        Assert.NotNull(error);
        Assert.True(error.Offset >= 0);
    }

    [Fact]
    public void RejectsNestingBeyondMaxDepth()
    {
        byte[] tooDeep = new byte[(BencodeReader.MaxDepth + 1) * 2];
        Array.Fill(tooDeep, (byte)'l', 0, BencodeReader.MaxDepth + 1);
        Array.Fill(tooDeep, (byte)'e', BencodeReader.MaxDepth + 1, BencodeReader.MaxDepth + 1);

        Assert.Throws<BencodeParseException>(() => BencodeReader.Parse(tooDeep));
    }

    [Fact]
    public void AcceptsNestingAtMaxDepth()
    {
        byte[] atLimit = new byte[BencodeReader.MaxDepth * 2];
        Array.Fill(atLimit, (byte)'l', 0, BencodeReader.MaxDepth);
        Array.Fill(atLimit, (byte)'e', BencodeReader.MaxDepth, BencodeReader.MaxDepth);

        Assert.IsType<BList>(BencodeReader.Parse(atLimit).Root);
    }

    [Fact]
    public void DictionaryLookupHandlesLongAndMissingKeys()
    {
        string longKey = new string('k', 300);
        BDictionary root = Assert.IsType<BDictionary>(
            BencodeReader.Parse(Encoding.ASCII.GetBytes($"d300:{longKey}i7ee")).Root);

        Assert.Equal(7L, Assert.IsType<BInteger>(root[longKey]).Value);
        Assert.False(root.TryGetValue("missing", out _));
    }
}
