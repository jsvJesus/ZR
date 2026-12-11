using Network.Client;
using Network.Protocol;
using Runtime.UI.MainMenu;

namespace Client.Views.MainMenu;

internal sealed partial class MainMenuView
{
    private ClientConnection? _chatConnection;
    private int _chatConnectionGeneration = -1;
    private long _chatMessageRevision = -1;
    private IReadOnlyList<MainMenuChatMessage> _chatMessages = Array.Empty<MainMenuChatMessage>();

    private void SynchronizeChat(ClientConnection? connection)
    {
        if (!ReferenceEquals(_chatConnection, connection) ||
            _chatConnectionGeneration != (connection?.ConnectionGeneration ?? -1))
        {
            ClearChatState();
            _chatConnection = connection;
            _chatConnectionGeneration = connection?.ConnectionGeneration ?? -1;
        }

        if (connection is not { IsConnected: true } || _state.Error != null)
        {
            ClearChatState();
            return;
        }

        if (_state.ChatAvailable && _chatMessageRevision == connection.MessageRevision)
        {
            return;
        }

        _chatMessageRevision = connection.MessageRevision;
        _chatMessages = connection.Messages
            .Select(message => new MainMenuChatMessage(message.DisplayName, message.Text))
            .ToArray();
        _state = _state with
        {
            ChatMessages = _chatMessages,
            ChatRevision = _state.ChatRevision + 1,
            ChatAvailable = true
        };
    }

    private void ProcessChatCommands()
    {
        string? text = _browser.TakeChatRequest();
        if (text == null)
        {
            return;
        }

        bool accepted = _state.Error == null && _state.ChatAvailable &&
            _connection is { IsConnected: true } connection &&
            ReferenceEquals(connection, _chatConnection) &&
            text.Length <= NetworkProtocol.MaxChatLength &&
            PacketCodec.IsValidChatText(text) && connection.TrySendChat(text);

        // This acknowledges local command processing, not server delivery. Only
        // ClientConnection.Messages supplies rows, including our server echo.
        _state = _state with
        {
            ChatSendRevision = _state.ChatSendRevision + 1,
            ChatError = accepted ? null : "chatSendRejected"
        };
    }

    private void ClearChatState()
    {
        bool hadChat = _state.ChatAvailable || _chatMessages.Count != 0;
        bool discardedRequest = _browser.TakeChatRequest() != null;
        _chatMessageRevision = -1;
        _chatMessages = Array.Empty<MainMenuChatMessage>();
        _state = _state with
        {
            ChatMessages = _chatMessages,
            ChatRevision = _state.ChatRevision + (hadChat ? 1 : 0),
            ChatSendRevision = _state.ChatSendRevision + (discardedRequest ? 1 : 0),
            ChatError = discardedRequest
                ? "chatSendRejected"
                : _state.ChatAvailable ? null : _state.ChatError,
            ChatAvailable = false
        };
    }
}
