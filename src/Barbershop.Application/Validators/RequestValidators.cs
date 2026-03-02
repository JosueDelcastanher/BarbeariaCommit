using Barbershop.Application.DTOs.Appointments;
using Barbershop.Application.DTOs.Auth;
using Barbershop.Application.DTOs.Barbers;
using Barbershop.Application.DTOs.Catalog;
using Barbershop.Application.DTOs.Schedule;
using FluentValidation;

namespace Barbershop.Application.Validators;

public sealed class RegisterCustomerRequestValidator : AbstractValidator<RegisterCustomerRequest>
{
    public RegisterCustomerRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(25);
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(25);
        RuleFor(x => x.Notes).MaximumLength(500);
        RuleFor(x => x.PhotoDataUrl).MaximumLength(2_000_000);
    }
}

public sealed class ServiceUpsertRequestValidator : AbstractValidator<ServiceUpsertRequest>
{
    public ServiceUpsertRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Price).GreaterThan(0);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 480);
    }
}

public sealed class ComboUpsertRequestValidator : AbstractValidator<ComboUpsertRequest>
{
    public ComboUpsertRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).SetValidator(new ComboItemRequestValidator());
        RuleFor(x => x.DiscountValue).GreaterThanOrEqualTo(0);
    }
}

public sealed class ComboItemRequestValidator : AbstractValidator<ComboItemRequest>
{
    public ComboItemRequestValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(10);
    }
}

public sealed class CouponUpsertRequestValidator : AbstractValidator<CouponUpsertRequest>
{
    public CouponUpsertRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Description).MaximumLength(250);
        RuleFor(x => x.DiscountValue).GreaterThan(0);
        RuleFor(x => x.MinimumOrderValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxUsages).GreaterThan(0);
        RuleFor(x => x.EndsAtLocal).GreaterThan(x => x.StartsAtLocal);
    }
}

public sealed class CreateBarberRequestValidator : AbstractValidator<CreateBarberRequest>
{
    public CreateBarberRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(25);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Specialty).MaximumLength(120);
        RuleFor(x => x.Bio).MaximumLength(500);
        RuleFor(x => x.PhotoDataUrl).MaximumLength(2_000_000);
        RuleFor(x => x.AppointmentBufferMinutes).InclusiveBetween(0, 60);
    }
}

public sealed class UpdateBarberRequestValidator : AbstractValidator<UpdateBarberRequest>
{
    public UpdateBarberRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(25);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Specialty).MaximumLength(120);
        RuleFor(x => x.Bio).MaximumLength(500);
        RuleFor(x => x.PhotoDataUrl).MaximumLength(2_000_000);
        RuleFor(x => x.AppointmentBufferMinutes).InclusiveBetween(0, 60);
    }
}

public sealed class ScheduleConfigRequestValidator : AbstractValidator<ScheduleConfigRequest>
{
    public ScheduleConfigRequestValidator()
    {
        RuleFor(x => x.SlotIntervalMinutes).InclusiveBetween(5, 60);
        RuleFor(x => x).Must(x => x.IsClosed || x.EndTime > x.StartTime)
            .WithMessage("EndTime must be greater than StartTime for open days.");
    }
}

public sealed class TimeBlockRequestValidator : AbstractValidator<TimeBlockRequest>
{
    public TimeBlockRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(250);
        RuleFor(x => x.EndsAtLocal).GreaterThan(x => x.StartsAtLocal);
    }
}

public sealed class AppointmentCreateRequestValidator : AbstractValidator<AppointmentCreateRequest>
{
    public AppointmentCreateRequestValidator()
    {
        RuleFor(x => x.CustomerUserId).NotEmpty();
        RuleFor(x => x.Date).NotEqual(default(DateOnly));
        RuleFor(x => x).Must(x => x.ServiceId.HasValue ^ x.ComboId.HasValue)
            .WithMessage("Either ServiceId or ComboId must be informed, but not both.");
    }
}

public sealed class AppointmentRescheduleRequestValidator : AbstractValidator<AppointmentRescheduleRequest>
{
    public AppointmentRescheduleRequestValidator()
    {
        RuleFor(x => x.RequestUserId).NotEmpty();
        RuleFor(x => x.Date).NotEqual(default(DateOnly));
    }
}

public sealed class AppointmentStatusChangeRequestValidator : AbstractValidator<AppointmentStatusChangeRequest>
{
    public AppointmentStatusChangeRequestValidator()
    {
        RuleFor(x => x.RequestUserId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(300);
    }
}

public sealed class PaymentStatusUpdateRequestValidator : AbstractValidator<PaymentStatusUpdateRequest>
{
    public PaymentStatusUpdateRequestValidator()
    {
        RuleFor(x => x.RequestUserId).NotEmpty();
    }
}

public sealed class WaitlistCreateRequestValidator : AbstractValidator<WaitlistCreateRequest>
{
    public WaitlistCreateRequestValidator()
    {
        RuleFor(x => x.CustomerUserId).NotEmpty();
        RuleFor(x => x.PreferredDate).NotEqual(default(DateOnly));
        RuleFor(x => x).Must(x => x.ServiceId.HasValue ^ x.ComboId.HasValue)
            .WithMessage("Either ServiceId or ComboId must be informed, but not both.");
    }
}

public sealed class ReviewCreateRequestValidator : AbstractValidator<ReviewCreateRequest>
{
    public ReviewCreateRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(500);
    }
}
