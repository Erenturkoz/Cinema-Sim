namespace Cinema.Game
{
    public interface IHoldUsable
    {
        string UseKey(Interactor who);
        void HoldUse(Interactor who, float dt);
    }
}
