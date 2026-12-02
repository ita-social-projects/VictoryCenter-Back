using VictoryCenter.BLL.DTOs.Admin.CompanyProfileRequisites;
using VictoryCenter.BLL.DTOs.Admin.Donate.CorrespondentBankDetails;
using VictoryCenter.BLL.DTOs.Admin.Donate.ForeignBankDetails;
using VictoryCenter.BLL.DTOs.Admin.Donate.UahBankDetails;
using VictoryCenter.BLL.Validators.CompanyProfile.Dto;
using VictoryCenter.BLL.Validators.Donate.CorrespondentBankDetails;
using VictoryCenter.BLL.Validators.Donate.ForeignBankDetails;
using VictoryCenter.BLL.Validators.Donate.UahBankDetails;

namespace VictoryCenter.UnitTests.ValidatorsTests.Donate;

public class BankIdentifierValidationTests
{
    public static IEnumerable<object[]> InvalidIbanValues()
    {
        yield return ["UA" + new string('1', 26) + "\n"];
        yield return ["UA" + new string('\u0661', 27)];
        yield return ["UA" + new string('\uff11', 27)];
        foreach (var separator in new[] { " ", "\t", "\r", "\0", "\n", "\u00a0", "\u200b" })
        {
            yield return ["UA" + new string('1', 13) + separator + new string('1', 13)];
        }

        yield return ["ua" + new string('1', 27)];
        yield return ["UA" + new string('1', 26)];
        yield return ["UA" + new string('1', 28)];
    }

    [Theory]
    [MemberData(nameof(InvalidIbanValues))]
    public void UkrainianIban_CreateAndUpdate_RejectMalformedValues(string value)
    {
        var uahValidator = new BaseUahBankDetailsDtoValidator();
        foreach (var dto in new BaseUahBankDetailsDto[] { Uah<CreateUahBankDetailsDto>(), Uah<UpdateUahBankDetailsDto>() })
        {
            dto.UkrainianIban = value;
            Assert.Contains(uahValidator.Validate(dto).Errors, error => error.PropertyName == nameof(dto.UkrainianIban));
        }

        var foreignValidator = new BaseForeignBankDetailsDtoValidator();
        foreach (var dto in new BaseForeignBankDetailsDto[] { Foreign<CreateForeignBankDetailsDto>(), Foreign<UpdateForeignBankDetailsDto>() })
        {
            dto.UkrainianIban = value;
            Assert.Contains(foreignValidator.Validate(dto).Errors, error => error.PropertyName == nameof(dto.UkrainianIban));
        }
    }

    [Theory]
    [InlineData("1234567\n")]
    [InlineData("123456\n8")]
    [InlineData("1234567\r")]
    [InlineData("1234567 ")]
    [InlineData("1234567\0")]
    [InlineData("1234567A")]
    [InlineData("\u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668")]
    public void Edrpou_DonationAndProfile_RejectMalformedValues(string value)
    {
        var validator = new BaseUahBankDetailsDtoValidator();
        foreach (var dto in new BaseUahBankDetailsDto[] { Uah<CreateUahBankDetailsDto>(), Uah<UpdateUahBankDetailsDto>() })
        {
            dto.Edrpou = value;
            Assert.Contains(validator.Validate(dto).Errors, error => error.PropertyName == nameof(dto.Edrpou));
        }

        var requisite = new BaseCompanyProfileRequisiteDto { Recipient = "Receiver", Address = "Address", Edrpou = value };
        Assert.Contains(
            new BaseCompanyProfileRequisiteDtoValidator().Validate(requisite).Errors,
            error => error.PropertyName == nameof(requisite.Edrpou));
    }

    [Theory]
    [InlineData("ABCDEFG\n")]
    [InlineData("ABCDEFGHIJ\n")]
    [InlineData("ABC\nEFGH")]
    [InlineData("ABCDEFG\r")]
    [InlineData("ABCDEFG ")]
    [InlineData("ABCDEFG\t")]
    [InlineData("ABCDEFG\0")]
    [InlineData("ABCDEFG-")]
    [InlineData("ABCDEFG\u0410")]
    [InlineData("ABCDEFG")]
    [InlineData("ABCDEFGHIJKL")]
    public void Swift_ForeignAndCorrespondentCreateAndUpdate_RejectMalformedValues(string value)
    {
        foreach (var dto in new BaseForeignBankDetailsDto[] { Foreign<CreateForeignBankDetailsDto>(), Foreign<UpdateForeignBankDetailsDto>() })
        {
            dto.Swift = value;
            Assert.Contains(new BaseForeignBankDetailsDtoValidator().Validate(dto).Errors, error => error.PropertyName == nameof(dto.Swift));
        }

        foreach (var dto in new BaseCorrespondentBankDetailsDto[] { new CreateCorrespondentBankDetailsDto(), new UpdateCorrespondentBankDetailsDto() })
        {
            dto.Name = "Bank";
            dto.Swift = value;
            Assert.Contains(new BaseCorrespondentBankDetailsDtoValidator().Validate(dto).Errors, error => error.PropertyName == nameof(dto.Swift));
        }
    }

    [Theory]
    [InlineData("BOFAUS3N")]
    [InlineData("BOFAUS3NX")]
    [InlineData("BOFAUS3NXX")]
    [InlineData("BOFAUS3NXXX")]
    [InlineData("bofaus3n")]
    [InlineData("12345678")]
    public void AsciiIdentifiers_PreserveExistingLengthAndCasePolicy(string swift)
    {
        var foreign = Foreign<CreateForeignBankDetailsDto>();
        foreign.Swift = swift;
        Assert.True(new BaseForeignBankDetailsDtoValidator().Validate(foreign).IsValid);
        Assert.True(new BaseCorrespondentBankDetailsDtoValidator().Validate(
            new CreateCorrespondentBankDetailsDto { Name = "Bank", Swift = swift }).IsValid);
        var uah = Uah<CreateUahBankDetailsDto>();
        uah.Edrpou = "00000001";
        Assert.True(new BaseUahBankDetailsDtoValidator().Validate(uah).IsValid);
        Assert.True(new BaseCompanyProfileRequisiteDtoValidator().Validate(
            new BaseCompanyProfileRequisiteDto { Recipient = "Receiver", Address = "Address", Edrpou = uah.Edrpou }).IsValid);
    }

    private static T Uah<T>()
        where T : BaseUahBankDetailsDto, new()
        => new() { Name = "Bank", Receiver = "Receiver", Edrpou = "12345678", UkrainianIban = "UA" + new string('1', 27), PaymentPurpose = "Donation" };

    private static T Foreign<T>()
        where T : BaseForeignBankDetailsDto, new()
        => new() { Name = "Bank", Receiver = "Receiver", Swift = "BOFAUS3N", UkrainianIban = "UA" + new string('1', 27), Address = "Address" };
}
