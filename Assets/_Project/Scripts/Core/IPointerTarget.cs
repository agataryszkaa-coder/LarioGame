namespace CleanWaters.Core
{
    /// <summary>
    /// Anything the aim line can point at and click with the trigger: world buttons, sorting bins…
    /// (Floating trash is handled by the pointer itself, because it needs the kayak cargo.)
    /// Put the collider on the "Pointable" layer.
    /// </summary>
    public interface IPointerTarget
    {
        /// <summary>False = ignored by the pointer (e.g. a hidden or disabled button).</summary>
        bool IsPointable { get; }

        void OnPointerEnter(Hand hand);
        void OnPointerExit(Hand hand);
        void OnPointerClick(Hand hand);
    }
}
