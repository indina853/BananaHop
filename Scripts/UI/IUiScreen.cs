using Godot;

namespace BabyMonkey;

public interface IUiScreen
{
    void Enter(UiContext context);
    void Exit(UiContext context);
    void Update(float delta, UiContext context);
    void HandleInput(VirtualInputManager input, UiContext context);
    void DrawSprites(CanvasItem canvas, UiContext context);
    void DrawText(CanvasItem canvas, UiContext context);
}
