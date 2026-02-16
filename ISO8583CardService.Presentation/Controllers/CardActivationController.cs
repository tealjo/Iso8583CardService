using Microsoft.AspNetCore.Mvc;
using ISO8583CardService.Application.DTOs;
using ISO8583CardService.Application.Interfaces;

namespace ISO8583CardService.Presentation.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class CardActivationController(ICardActivationService cardActivationService) : ControllerBase
	{
		[HttpPost]
		public async Task<ActionResult<CardActivationResponse>> ActivateCard(CardActivationRequestDto request, CancellationToken cancellationToken)
		{
			try
			{
				var response = await cardActivationService.ActivateCard(request, cancellationToken);

				return response.Success ? Ok(response) : BadRequest(response);
			}
			catch (OperationCanceledException)
			{
				return StatusCode(504, "Timed out waiting for client response.");
			}
		}
	}
}
