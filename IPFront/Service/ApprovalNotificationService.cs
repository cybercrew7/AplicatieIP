namespace IPFront.Service
{
    /// <summary>Scoped notifier so the sidebar pending-approvals badge refreshes immediately after a review.</summary>
    public class ApprovalNotificationService
    {
        public event Action? OnChanged;

        public void NotifyChanged() => OnChanged?.Invoke();
    }
}