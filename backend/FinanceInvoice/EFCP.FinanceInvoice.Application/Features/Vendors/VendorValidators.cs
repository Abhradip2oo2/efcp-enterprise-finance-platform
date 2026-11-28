using FluentValidation;

namespace EFCP.FinanceInvoice.Application.Features.Vendors;

public sealed class RegisterVendorRequestValidator : AbstractValidator<RegisterVendorRequest>
{
    public RegisterVendorRequestValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Gstin).NotEmpty().Length(15)
            .Matches("^[0-9]{2}[A-Za-z]{5}[0-9]{4}[A-Za-z]{1}[1-9A-Za-z]{1}[Zz][0-9A-Za-z]{1}$")
            .WithMessage("GSTIN must follow the 15-character Indian GSTIN format (e.g., 27AAACA1234A1Z5).");
        RuleFor(x => x.Pan).NotEmpty().Length(10)
            .Matches("^[A-Za-z]{5}[0-9]{4}[A-Za-z]{1}$")
            .WithMessage("PAN must follow the 10-character PAN format (e.g., AAACA1234A).");
        RuleFor(x => x.StateCode).NotEmpty().Length(2).Matches("^[0-9A-Za-z]{2}$");
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.ContactPhone).MaximumLength(30);
        RuleFor(x => x.BankAccountNumberMasked).MaximumLength(30);
        RuleFor(x => x.IfscCode).MaximumLength(15);
    }
}

public sealed class UpdateVendorRequestValidator : AbstractValidator<UpdateVendorRequest>
{
    public UpdateVendorRequestValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StateCode).NotEmpty().Length(2).Matches("^[0-9A-Za-z]{2}$");
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.ContactPhone).MaximumLength(30);
        RuleFor(x => x.BankAccountNumberMasked).MaximumLength(30);
        RuleFor(x => x.IfscCode).MaximumLength(15);
    }
}
