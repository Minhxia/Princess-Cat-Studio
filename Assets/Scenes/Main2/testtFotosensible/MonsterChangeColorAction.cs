using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción que cambia el color del material del renderer del monstruo.
// Se aplica una sola vez al entrar en el estado (Begin), no en cada Tick.
public class MonsterChangeColorAction
{
    private readonly Renderer _renderer;
    private readonly Color _color;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private MaterialPropertyBlock _propertyBlock;

    public MonsterChangeColorAction(Renderer renderer, Color color)
    {
        _renderer = renderer;
        _color = color;
    }

    public void Begin()
    {
        if (_renderer == null)
            return;

        if (_propertyBlock == null)
            _propertyBlock = new MaterialPropertyBlock();

        _renderer.GetPropertyBlock(_propertyBlock);
        // Cubrimos tanto URP/HDRP (_BaseColor) como Built-in (_Color)
        _propertyBlock.SetColor(BaseColorId, _color);
        _propertyBlock.SetColor(ColorId, _color);
        _renderer.SetPropertyBlock(_propertyBlock);
    }

    public Status Tick()
    {
        return Status.Running;
    }
}
