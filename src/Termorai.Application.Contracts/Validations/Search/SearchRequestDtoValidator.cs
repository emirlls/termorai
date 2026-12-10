using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Search;

namespace Termorai.Validations.Search;

public class SearchRequestDtoValidator : AbstractValidator<SearchRequestDto>
{
    public SearchRequestDtoValidator()
    {
        RuleFor(x => x.Query).NotEmpty().MaximumLength(SearchConstants.QueryMaxLength);
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x.MaxResultCount).InclusiveBetween(1, SearchConstants.MaxResultCount).When(x => x.MaxResultCount.HasValue);
    }
}
