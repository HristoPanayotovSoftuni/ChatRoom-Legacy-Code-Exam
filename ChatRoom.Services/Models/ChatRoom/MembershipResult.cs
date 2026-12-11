namespace ChatRoom.Services.Models.ChatRoom
{
    /// <summary>
    /// Outcome of an attempt to add a user to, or remove a user from, a chat room.
    /// </summary>
    public enum MembershipResult
    {
        Success,
        RoomNotFound,
        UserNotFound,
        NotOwner,
        AlreadyMember,
        NotMember,
        CannotRemoveOwner,
    }
}
