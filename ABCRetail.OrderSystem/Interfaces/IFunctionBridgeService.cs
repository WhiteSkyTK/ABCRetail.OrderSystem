namespace ABCRetail.OrderSystem.Interfaces
{
    /// <summary>
    /// Silently forwards application events to Azure Functions running in the background.
    /// Controllers call this AFTER their primary operation succeeds.
    /// </summary>
    public interface IFunctionBridgeService
    {
        Task StoreCustomerAsync(string firstName, string lastName, string email, string phone);
        Task UploadMediaAsync(Stream fileStream, string fileName);
        Task ProcessOrderAsync(string orderId, string customerEmail, decimal totalAmount, string status = "Pending");
        Task ArchiveLogAsync(string category, string message);
    }
}