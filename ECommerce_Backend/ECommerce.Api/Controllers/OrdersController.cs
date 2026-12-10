using System.Security.Claims;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController(IOrderService service) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponse>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await service.GetByIdAsync(id, cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(OrderRequest request, CancellationToken cancellationToken)
    {
        var order = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.OrderId }, order);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<OrderResponse>> Update(
        int id,
        OrderRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.UpdateAsync(id, request, cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<OrderDetailsResponse>> UpdateStatus(
        int id,
        OrderStatusRequest request,
        [FromServices] IOrderManagementService orderManagement,
        CancellationToken cancellationToken) =>
        Ok(await orderManagement.UpdateStatusAsync(id, request, cancellationToken));

    [Authorize(Roles = "Customer")]
    [HttpPost("checkout")]
    public async Task<ActionResult<OrderDetailsResponse>> Checkout(
        CheckoutRequest request,
        [FromServices] IOrderManagementService orderManagement,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var order = await orderManagement.CheckoutAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetHistoryOrder), new { id = order.OrderId }, order);
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<OrderDetailsResponse>>> GetHistory(
        [FromServices] IOrderManagementService orderManagement,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await orderManagement.GetHistoryAsync(userId, cancellationToken));
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("history/{id:int}")]
    public async Task<ActionResult<OrderDetailsResponse>> GetHistoryOrder(
        int id,
        [FromServices] IOrderManagementService orderManagement,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await orderManagement.GetOrderAsync(userId, id, cancellationToken));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("history/{id:int}/payments")]
    public async Task<ActionResult<PaymentResponse>> Pay(
        int id,
        PaymentRequest request,
        [FromServices] IOrderManagementService orderManagement,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await orderManagement.ProcessPaymentAsync(userId, id, request, cancellationToken));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("history/{id:int}/cancel")]
    public async Task<ActionResult<OrderDetailsResponse>> Cancel(
        int id,
        [FromServices] IOrderManagementService orderManagement,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return Ok(await orderManagement.CancelAsync(userId, id, cancellationToken));
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
}
