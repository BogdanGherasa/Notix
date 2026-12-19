namespace Notix.Api.Models.Enums;

public enum ActivityAction
{
    Register,
    Login,
    LoginFailed,
    Logout,

    MaterialCreated,
    MaterialUpdated,
    MaterialDeleted,
    FileRejected,

    MaterialApproved,
    MaterialRejected,
    UserBlocked,
    UserUnblocked,
    CatalogDataChanged,

    OrderCreated,
    OrderPaid,
    Download,
    ReviewCreated,

    ContactMessage
}
