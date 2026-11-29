using Com.Ctrip.Framework.Apollo.OpenApi.Model;
using System.Globalization;

namespace Com.Ctrip.Framework.Apollo.OpenApi;

public static class UserClientExtensions
{
    extension(IOpenApiClient client)
    {
        /// <summary>Searches users. Requires ManageUsers permission.</summary>
        public Task<IReadOnlyList<UserInfo>?> SearchUsers(string keyword, bool includeInactiveUsers = false, int offset = 0, int limit = 10, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(keyword);
            return client.ThrowIfNull().Get<IReadOnlyList<UserInfo>>($"users?keyword={WebUtility.UrlEncode(keyword)}&includeInactiveUsers={includeInactiveUsers.ToString().ToLowerInvariant()}&offset={offset.ToString(CultureInfo.InvariantCulture)}&limit={limit.ToString(CultureInfo.InvariantCulture)}", cancellationToken);
        }

        /// <summary>Gets a user by ID. Requires ManageUsers permission.</summary>
        public Task<UserInfo?> GetUser(string userId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(userId);
            return client.ThrowIfNull().Get<UserInfo>($"users/{Uri.EscapeDataString(userId)}", cancellationToken);
        }

        /// <summary>Creates or updates a user. Consumer tokens require an operator.</summary>
        public Task SaveUser(User user, bool isCreate, string? @operator = null, CancellationToken cancellationToken = default)
        {
            user.ThrowIfNull();
            var url = $"users?isCreate={isCreate.ToString().ToLowerInvariant()}";
            if (@operator != null) url += $"&operator={WebUtility.UrlEncode(@operator)}";
            return client.ThrowIfNull().Send(url, HttpMethod.Post, user, cancellationToken);
        }

        /// <summary>Changes a user's enabled status. Consumer tokens require an operator.</summary>
        public Task SetUserEnabled(User user, string? @operator = null, CancellationToken cancellationToken = default)
        {
            user.ThrowIfNull();
            var url = "users/enabled";
            if (@operator != null) url += $"?operator={WebUtility.UrlEncode(@operator)}";
            return client.ThrowIfNull().Send(url, HttpMethod.Put, user, cancellationToken);
        }
    }
}
