namespace ksp1.Services
{
    public static class DatabaseSchema
    {
        public static string Name { get; private set; } = "dbo";
        public static string SubscriptionName { get; private set; } = "dbo";

        public static void Use(string name, string? subscriptionName = null)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "dbo" : name;
            SubscriptionName = string.IsNullOrWhiteSpace(subscriptionName) ? Name : subscriptionName;
        }
    }
}
