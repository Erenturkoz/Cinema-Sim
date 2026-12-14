namespace Cinema.Game
{
    /// <summary>Something the player can look at and press E (or F) on. An empty key means no text.</summary>
    public interface IInteractable
    {
        string PromptKey(Interactor who);
        void Interact(Interactor who);
        string AltPromptKey(Interactor who);
        void AltInteract(Interactor who);
    }
}
