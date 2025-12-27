using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace l3
{

    public class OrderItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
    }

    public class OrderDto
    {
        public int CustomerId { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public bool DeliveryRequired { get; set; }
        public List<OrderItemDto> Items { get; set; } = new();
    }

    public class Product
    {
        public int Id { get; set; }
        public int Stock { get; set; }
    }

    public class Customer
    {
        public int Id { get; set; }
    }

    public interface IOrderRepository
    {
        Task AddAsync(Order order);
        Task<Order?> GetByIdWithItemsAsync(int orderId);
        Task UpdateAsync(Order order);
    }

    public interface IProductRepository
    {
        Task<Product?> GetByIdAsync(int productId);
    }

    public interface ICustomerRepository
    {
        Task<Customer?> GetByIdAsync(int customerId);
    }

    public interface IValidationService
    {
        bool ValidateOrder(OrderDto dto);
    }

    public interface IOrderService
    {
        Task<bool> CreateOrderAsync(OrderDto dto);
        Task<Order?> GetOrderAsync(int orderId);
        Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus);
    }
    public class OrderService : BaseService, IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IProductRepository _productRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IValidationService _validationService;

        public OrderService(
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            ICustomerRepository customerRepository,
            IValidationService validationService,
            Logger logger)
            : base(logger)
        {
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            _customerRepository = customerRepository;
            _validationService = validationService;
        }

        public async Task<bool> CreateOrderAsync(OrderDto dto)
        {
            if (!await ValidateBeforeCreateAsync(dto))
                return false;

            var order = BuildOrderFromDto(dto);
            await _orderRepository.AddAsync(order);

            LogOperation($"CreateOrder: Customer={dto.CustomerId}, Total={order.TotalAmount}");
            return true;
        }

        private Order BuildOrderFromDto(OrderDto dto)
        {
            // Replace Temp with Query: суммарная стоимость считается прямо при инициализации.
            return new Order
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
        }

       
        private async Task<bool> ValidateBeforeCreateAsync(OrderDto dto)
        {
            if (!_validationService.ValidateOrder(dto))
                return false;

            var customer = await _customerRepository.GetByIdAsync(dto.CustomerId);
            if (customer == null)
                return false;

            return await AreProductsAvailableAsync(dto.Items);
        }

      
        private async Task<bool> AreProductsAvailableAsync(IEnumerable<OrderItemDto> items)
        {
            foreach (var item in items)
            {
                var product = await _productRepository.GetByIdAsync(item.ProductId);
                if (product == null || product.Stock < item.Quantity)
                    return false;
            }

            return true;
        }

        public async Task<Order?> GetOrderAsync(int orderId)
        {
            return await _orderRepository.GetByIdWithItemsAsync(orderId);
        }

       
        public async Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus)
        {
            var order = await _orderRepository.GetByIdWithItemsAsync(orderId);
            if (!CanChangeStatus(order, newStatus))
                return false;

            order.Status = newStatus;
            await _orderRepository.UpdateAsync(order);

            LogOperation($"ChangeStatus: Order={orderId}, NewStatus={newStatus}");
            return true;
        }

        private bool CanChangeStatus(Order? order, OrderStatus newStatus)
        {
            if (order == null)
                return false;

            return order.CanChangeStatusTo(newStatus);
        }
    }
}
