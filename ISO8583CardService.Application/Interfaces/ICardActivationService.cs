using ISO8583CardService.Application.DTOs;

namespace ISO8583CardService.Application.Interfaces
{
	public interface ICardActivationService
	{
		public Task<CardActivationResponse> ActivateCard(CardActivationRequestDto activationRequestDto, CancellationToken cancellationToken = default);
	}
}
