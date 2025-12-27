using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace l3
{
    
    public enum OrderStatus
    {
        New,
        InProgress,
        Completed,
        Canceled
    }

    public class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime OrderDate { get; set; }
        public bool DeliveryRequired { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public List<OrderItem> Items { get; set; } = new();
    }

    public class OrderItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
    }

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

    
    public abstract class BaseOrderService
    {
       
        protected readonly IOrderRepository _orderRepository;
        protected readonly IProductRepository _productRepository;
        protected readonly ICustomerRepository _customerRepository;
        protected readonly IValidationService _validationService;

        protected BaseOrderService(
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

        
        protected Order BuildOrderFromDto(OrderDto dto)
        {
            return new Order
            {
                CustomerId = dto.CustomerId,
                OrderDate = DateTime.Now,
                Status = OrderStatus.New,
                PaymentMethod = dto.PaymentMethod,
                DeliveryRequired = dto.DeliveryRequired,
                TotalAmount = CalculateTotalAmount(dto.Items),
                Items = dto.Items.Select(i => new OrderItem
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Discount = i.Discount
                }).ToList()
            };
        }

        
        protected decimal CalculateTotalAmount(IEnumerable<OrderItemDto> items)
        {
            return items.Sum(i => i.UnitPrice * i.Quantity);
        }

       
        protected virtual bool IsStatusTransitionAllowed(OrderStatus current, OrderStatus next)
        {
            // простая матрица переходов по умолчанию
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

    
    public class OrderService : BaseOrderService, IOrderService
    {
       
        private readonly decimal _specialOrderLimit;

        public OrderService(
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            ICustomerRepository customerRepository,
            IValidationService validationService,
            decimal specialOrderLimit = 100000m)
            : base(orderRepository, productRepository, customerRepository, validationService)
        {
            _specialOrderLimit = specialOrderLimit;
        }

        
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

            var order = BuildOrderFromDto(dto);

           
            if (order.TotalAmount > _specialOrderLimit)
            {
                
                return false;
            }

            await _orderRepository.AddAsync(order);
            return true;
        }

        public async Task<Order?> GetOrderAsync(int orderId)
        {
            return await _orderRepository.GetByIdWithItemsAsync(orderId);
        }

        public async Task<bool> ChangeStatusAsync(int orderId, OrderStatus newStatus)
        {
            var order = await _orderRepository.GetByIdWithItemsAsync(orderId);
            if (order == null)
                return false;

            // Используем метод, поднятый в базу и переопределённый здесь
            if (!IsStatusTransitionAllowed(order.Status, newStatus))
                return false;

            order.Status = newStatus;
            await _orderRepository.UpdateAsync(order);
            return true;
        }

       
        protected override bool IsStatusTransitionAllowed(OrderStatus current, OrderStatus next)
        {
            // сначала используем базовые правила
            if (base.IsStatusTransitionAllowed(current, next))
                return true;

            if (current == OrderStatus.Completed && next == OrderStatus.Canceled)
                return true;

            return false;
        }
    }
}
