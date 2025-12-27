using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
//bhbiujokj
namespace l3
{
    public interface IOrderService
    {
        Task<bool> CreateOrderAsync(OrderDto dto);
        Task<Order?> GetOrderAsync(int orderId);
        Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus);
    }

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

        /// <summary>
        /// Создание нового заказа: проверка DTO, клиента и наличия товаров.
        /// </summary>
        public async Task<bool> CreateOrderAsync(OrderDto dto)
        {
            if (!_validationService.ValidateOrder(dto))
                return false;

            var customer = await _customerRepository.GetByIdAsync(dto.CustomerId);
            if (customer == null)
                return false;

            // Проверка наличия товаров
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

            // тут же можно списать резерв по складу, если логика это подразумевает

            return true;
        }

        /// <summary>
        /// Получить заказ с деталями по идентификатору.
        /// </summary>
        public async Task<Order?> GetOrderAsync(int orderId)
        {
            return await _orderRepository.GetByIdWithItemsAsync(orderId);
        }

        /// <summary>
        /// Смена статуса заказа (например, New → InProgress → Completed / Canceled).
        /// </summary>
        public async Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus)
        {
            var order = await _orderRepository.GetByIdWithItemsAsync(orderId);
            if (order == null)
                return false;

            // простейшие правила перехода статусов; при желании усложняются
            if (!IsStatusTransitionAllowed(order.Status, newStatus))
                return false;

            order.Status = newStatus;
            await _orderRepository.UpdateAsync(order);
            return true;
        }

        private bool IsStatusTransitionAllowed(OrderStatus current, OrderStatus next)
        {
            // пример простой матрицы переходов
            return (current, next) switch
            {
                (OrderStatus.New, OrderStatus.InProgress) => true,
                (OrderStatus.InProgress, OrderStatus.Completed) => true,
                (OrderStatus.New, OrderStatus.Canceled) => true,
                (OrderStatus.InProgress, OrderStatus.Canceled) => true,
                _ => false
            };
        }
    }
}
