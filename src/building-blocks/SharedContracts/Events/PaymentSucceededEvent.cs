namespace SharedContracts.Events;

public class PaymentSucceededEvent
{
    public Guid OrderId { get; set; }
    public Guid PaymentId { get; set; }
    public decimal Amount { get; set; }
    public DateTime Timestamp { get; set; }
}
