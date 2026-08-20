namespace Bookstore.Domain.Customers
{
    public class CreateOrUpdateCustomerDto
    {
        public CreateOrUpdateCustomerDto(
            string? CustomerSub,
            string? Username,
            string? FirstName,
            string? LastName)
        {
            this.CustomerSub = CustomerSub ?? string.Empty;
            this.Username = Username ?? string.Empty;
            this.FirstName = FirstName ?? string.Empty;
            this.LastName = LastName ?? string.Empty;
        }

        public string CustomerSub { get; }
        public string Username { get; }
        public string FirstName { get; }
        public string LastName { get; }
    }
}
