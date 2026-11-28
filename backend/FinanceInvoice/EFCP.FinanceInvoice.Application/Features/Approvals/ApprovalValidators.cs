using FluentValidation;

namespace EFCP.FinanceInvoice.Application.Features.Approvals;

public sealed class ApprovalRuleInputValidator : AbstractValidator<ApprovalRuleInput>
{
    public ApprovalRuleInputValidator()
    {
        RuleFor(x => x.StepOrder).GreaterThan(0);
        RuleFor(x => x.MinAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.MaxAmount)
            .Must((rule, max) => !max.HasValue || max.Value >= rule.MinAmount)
            .WithMessage("MaxAmount must be greater than or equal to MinAmount.");
        RuleFor(x => x.RequiredRoleName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SlaHours).GreaterThan(0);
    }
}

public sealed class SaveApprovalWorkflowRequestValidator : AbstractValidator<SaveApprovalWorkflowRequest>
{
    public SaveApprovalWorkflowRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Rules).NotEmpty().WithMessage("Workflow must contain at least one approval rule.");
        RuleForEach(x => x.Rules).SetValidator(new ApprovalRuleInputValidator());
    }
}

public sealed class DelegateApprovalRequestValidator : AbstractValidator<DelegateApprovalRequest>
{
    public DelegateApprovalRequestValidator()
    {
        RuleFor(x => x.DelegateToUserId).NotEmpty();
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}
