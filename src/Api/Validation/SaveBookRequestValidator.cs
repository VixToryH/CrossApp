using Api.Contracts;
using FluentValidation;

namespace Api.Validation;

public sealed class SaveBookRequestValidator : AbstractValidator<SaveBookRequest>
{
    public SaveBookRequestValidator()
    {
        RuleFor(x => x.Isbn)
            .NotEmpty().WithMessage("ISBN обов'язковий.")
            .MaximumLength(32).WithMessage("ISBN не повинен перевищувати 32 символи.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Назва книги обов'язкова.")
            .MaximumLength(200).WithMessage("Назва книги не повинна перевищувати 200 символів.");
    }
}