namespace SimplePlanes2Minimap
{
    internal static class InputCapture
    {
        public static bool PointerOverMinimap { get; private set; }
        public static bool LargeMapKeyboardActive { get; private set; }
        public static bool IsInternalInputReadActive { get; private set; }

        public static bool ShouldBlockMouseInput
        {
            get { return PointerOverMinimap; }
        }

        public static bool ShouldBlockLargeMapKeyboardInput
        {
            get { return LargeMapKeyboardActive; }
        }

        public static void SetPointerOverMinimap(bool pointerOverMinimap)
        {
            PointerOverMinimap = pointerOverMinimap;
        }

        public static void SetLargeMapKeyboardActive(bool largeMapKeyboardActive)
        {
            LargeMapKeyboardActive = largeMapKeyboardActive;
        }

        public static void BeginInternalInputRead()
        {
            IsInternalInputReadActive = true;
        }

        public static void EndInternalInputRead()
        {
            IsInternalInputReadActive = false;
        }
    }
}
