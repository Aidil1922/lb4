using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static l3.OrderService;

namespace l3
{
    internal class OrderService
    {
        public class OrderService : IOrderService
        {
            private readonly IOrderRepository _orderRepository;
            private readonly IProductRepository _productRepository;
            private readonly ICustomerRepository _customerRepository;
            private readonly IValidationService _validationService;

            public OrderService(
                IOrderRepository orderRepository,
                IProductRepository productRepository,
                ICustomerRepository customerRepository,
                IValidationService validationService)
            {
                _orderRepository = orderRepository;
                _productRepository = productRepository;
                _customerRepository = customerRepository;
                _validationService = validationService;
            }

            // Пример метода регистрации заказа
            public async Task<bool> CreateOrderAsync(OrderDto dto)
            {
                if (!_validationService.ValidateOrder(dto))
                    return false;

                var customer = await _customerRepository.GetByIdAsync(dto.CustomerId);
                if (customer == null)
                    return false;

                // проверка наличия товаров
                foreach (var item in dto.Items)
                {
                    var product = await _productRepository.GetByIdAsync(item.ProductId);
                    if (product == null || product.Stock < item.Quantity)
                        return false;
                }

                var order = new Order
                {
                    CustomerId = dto.CustomerId,
                    OrderDate = DateTime.Now,
                    Status = OrderStatus.New,
                    PaymentMethod = dto.PaymentMethod,
                    DeliveryRequired = dto.DeliveryRequired,
                    TotalAmount = dto.Items.Sum(i => i.UnitPrice * i.Quantity),
                    Items = dto.Items.Select(i => new OrderItem
                    {
                        ProductId = i.ProductId,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        Discount = i.Discount
                    }).ToList()
                };

                await _orderRepository.AddAsync(order);
                return true;
            }
        }

    }
}
