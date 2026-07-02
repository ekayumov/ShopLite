using Microsoft.AspNetCore.Mvc;
using ShopLite.Application.DTOs.Orders;
using ShopLite.Application.Interfaces;

namespace ShopLite.Controllers;

/// <summary>
/// REST API для работы с заказами.
/// </summary>
[ApiController]
[Route("api/orders")]
public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponseDto>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetOrdersAsync(cancellationToken);

        return Ok(orders);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponseDto>> GetOrderById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await _orderService.GetOrderByIdAsync(
            id,
            cancellationToken);

        if (order is null)
        {
            return NotFound(new
            {
                message = "Заказ не найден."
            });
        }

        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderResponseDto>> CreateOrder(
        [FromBody] CreateOrderRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.CreateOrderAsync(
            request,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = result.Value!.Id },
            result.Value);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<OrderResponseDto>> UpdateOrderStatus(
        Guid id,
        [FromBody] UpdateOrderStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.UpdateOrderStatusAsync(
            id,
            request,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.DeleteOrderAsync(
            id,
            cancellationToken);

        if (!result.Success)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return NoContent();
    }
}