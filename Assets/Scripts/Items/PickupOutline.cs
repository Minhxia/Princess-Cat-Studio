using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;    // renderizado y formato de los índices

[DisallowMultipleComponent]

// Mesh         ->    contiene la geometría: vértices, triángulos, etc.
// MeshFilter   ->    referencia la malla que utiliza el GameObject
// MeshRenderer ->    se encarga de dibujarla con sus materiales

// Clase que prepara los elementos necesarios para dibujar el contorno de los objetos recogibles
// y que lo muestra o lo oculta en función de la situación. Se dibujan copias de la silueta
// desplazadas en pantalla en lugar de ensanchar la geometría siguiendo sus normales.
public class PickupOutline : MonoBehaviour
{
    [Header("Outline")]
    [SerializeField] private Material _outlineMaterial; // para dibujar el contorno
    [SerializeField] private Material _maskMaterial;    // para la técnica stencil

    // si está vacío, se usan todos los MeshRenderer del objeto y sus hijos
    [SerializeField] private MeshRenderer[] _targetRenderers;

    // direcciones en las que se desplaza la copia del objeto en el shader
    // son los 8 vecinos del píxel original (horizontal, vertical y diagonales)
    private static readonly Vector2[] Directions =
    {
        new Vector2(-1, -1), new Vector2(0, -1), new Vector2(1, -1),
        new Vector2(-1,  0),                     new Vector2(1,  0),
        new Vector2(-1,  1), new Vector2(0,  1), new Vector2(1,  1)
    };

    // se guardan los identificadores de las propiedades del shader para acceder a ellas mediante su ID
    private static readonly int UseMeshOffsetsId = Shader.PropertyToID("_UseMeshOffsets");
    private static readonly int OutlineOffsetId = Shader.PropertyToID("_OutlineOffset");

    // se guardan juntos los elementos relativos a cada parte del modelo,
    // ya que podemos tener uno o varios renderizadores para su contorno
    private sealed class OutlinePart
    {
        public MeshRenderer Source; // renderizador original del objeto
        public MeshRenderer Mask;   // máscara de su silueta original
        public readonly List<MeshRenderer> Visuals = new List<MeshRenderer>(); // auxiliares del contorno
    }

    private readonly List<OutlinePart> _parts = new List<OutlinePart>(); // partes del modelo que tienen contorno
    private readonly Dictionary<Mesh, Mesh> _createdMeshes = new Dictionary<Mesh, Mesh>(); // relación entre las mallas originales y las auxiliares ya creadas

    private void Awake()
    {
        // ambos materiales son necesarios para dibujar el contorno con stencil
        if (_outlineMaterial == null || _maskMaterial == null ||
            _outlineMaterial.shader.name != "Custom/PickupOutlineStencil" ||
            _maskMaterial.shader.name != "Custom/PickupOutlineMask")
        {
            Debug.LogWarning("[PickupOutline] Asigna los materiales de contorno stencil y máscara.", this);
            return;
        }

        MeshRenderer[] renderers = _targetRenderers != null && _targetRenderers.Length > 0
            ? _targetRenderers : GetComponentsInChildren<MeshRenderer>(true);
        // con (true) se incluyen también los hijos inactivos!
        // se lleva un registro de los renderizadores procesados para no preparar ninguno dos veces
        HashSet<MeshRenderer> processed = new HashSet<MeshRenderer>();

        // se obtiene la malla de cada parte del modelo
        foreach (MeshRenderer source in renderers)
        {
            if (source == null || !processed.Add(source))
                continue;

            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;

            // se utiliza la malla compartida, sin modificar la geometría original
            Mesh mesh = filter.sharedMesh;
            if (mesh.subMeshCount == 0)
                continue;

            // se prepara la estructura donde se guardarán los elementos de esta parte
            OutlinePart part = new OutlinePart { Source = source };

            // MÁSCARA
            // se crea una copia con la silueta original para marcarla en el stencil, sin dibujar color
            part.Mask = CreateRenderer(source, mesh, _maskMaterial, "PickupOutlineMask");

            // CONTORNO
            // se intenta crear una malla auxiliar que contiene las 8 copias del objeto
            // de esta manera se pueden dibujar todas con un único MeshRenderer y un solo material
            Mesh outlineMesh = GetOrCreateOutlineMesh(mesh);
            if (outlineMesh != null)
            {
                MeshRenderer visual = CreateRenderer(source, outlineMesh, _outlineMaterial, "PickupOutlineVisual");
                // el shader obtiene la dirección de cada copia a través de los UV de la malla
                SetOffset(visual, true, Vector2.zero);
                visual.localBounds = ExpandedBounds(source);
                part.Visuals.Add(visual);
            }
            else
            {
                // si no se puede generar la malla auxiliar (por ejemplo, porque no es legible),
                // se utiliza la malla original para cada una de las direcciones
                // así no es necesario activar Read/Write en todos los modelos
                for (int i = 0; i < Directions.Length; i++)
                {
                    MeshRenderer visual = CreateRenderer(source, mesh, _outlineMaterial,
                        "PickupOutlineVisual_" + i);
                    // en este caso se pasa la dirección al shader mediante el renderizador
                    SetOffset(visual, false, Directions[i]);
                    visual.localBounds = ExpandedBounds(source);
                    part.Visuals.Add(visual);
                }
            }

            // se guardan las referencias de esta parte del objeto
            _parts.Add(part);
        }
    }

    // Crea un objeto auxiliar para dibujar la máscara o el contorno, a partir de una malla y un material
    private static MeshRenderer CreateRenderer(MeshRenderer source, Mesh mesh, Material material, string objectName)
    {
        // se crea como hijo de la pieza original para seguir su posición, rotación y escala
        GameObject obj = new GameObject(objectName);
        obj.layer = source.gameObject.layer;
        obj.transform.SetParent(source.transform, false);

        // se le añaden los componentes visuales
        MeshFilter filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
        renderer.enabled = false; // para que empiece apagado
        // se desactivan sus sombras e iluminación, sólo se utiliza para preparar el efecto
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.localBounds = source.localBounds;

        // se asigna el mismo material a todas las submallas del objeto auxiliar
        Material[] materials = new Material[mesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = material;

        renderer.sharedMaterials = materials;
        return renderer;
    }

    // Configura cómo se obtiene en el shader la dirección del desplazamiento de la silueta
    private static void SetOffset(MeshRenderer renderer, bool useMeshOffsets, Vector2 offset)
    {
        // se configuran las propiedades sólo para este MeshRenderer, sin modificar el material compartido
        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        properties.SetFloat(UseMeshOffsetsId, useMeshOffsets ? 1f : 0f); // indica si se utilizan los UV
        properties.SetVector(OutlineOffsetId, new Vector4(offset.x, offset.y, 0f, 0f)); // dirección alternativa
        renderer.SetPropertyBlock(properties);
    }

    // Amplía la caja que Unity utiliza para comprobar la visibilidad del objeto
    // el contorno se desplaza en pantalla, así que se añade un margen para que no se descarte antes de tiempo
    private static Bounds ExpandedBounds(MeshRenderer source)
    {
        Bounds bounds = source.localBounds;
        Vector3 scale = source.transform.lossyScale;    // escala global aprox.
        const float worldPadding = 0.1f; // margen en unidades de mundo; no es el grosor del contorno

        // se pasa dicho margen a espacio local teniendo en cuenta la escala del objeto en cada eje
        bounds.Expand(new Vector3(
            2f * worldPadding / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
            2f * worldPadding / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
            2f * worldPadding / Mathf.Max(Mathf.Abs(scale.z), 0.0001f)));
        return bounds;
    }

    // Crea la malla del contorno, que contiene las 8 copias del objeto original
    private Mesh GetOrCreateOutlineMesh(Mesh source)
    {
        // si ya existe una malla auxiliar para esta malla original, se reutiliza
        if (_createdMeshes.TryGetValue(source, out Mesh cached))
            return cached;

        // para crear la copia hay que poder acceder a los datos de la malla original
        if (!source.isReadable || source.vertexCount == 0)
            return null;

        // como las submallas del contorno utilizan el mismo material, se reúnen los índices
        // de sus triángulos en una lista; si alguna usa otra topología se emplea la alternativa
        List<int> sourceIndices = new List<int>();
        for (int s = 0; s < source.subMeshCount; s++)
        {
            if (source.GetTopology(s) != MeshTopology.Triangles)
                return null;
            sourceIndices.AddRange(source.GetIndices(s));
        }
        if (sourceIndices.Count == 0)
            return null;

        // se obtienen los vértices originales y se guardan las cantidades necesarias para las copias
        Vector3[] sourceVertices = source.vertices;
        int vertexCount = sourceVertices.Length;
        int indexCount = sourceIndices.Count;
        int copyCount = Directions.Length;

        // se reserva espacio para los vértices, sus direcciones y los índices de las 8 copias
        Vector3[] vertices = new Vector3[vertexCount * copyCount];
        Vector2[] offsets = new Vector2[vertices.Length]; // dirección del desplazamiento de cada vértice
        int[] indices = new int[indexCount * copyCount];  // vértices que forman los triángulos

        for (int copy = 0; copy < copyCount; copy++)
        {
            // posición a partir de la que se guardarán los datos de esta copia en los arrays
            int vertexOffset = copy * vertexCount;
            int indexOffset = copy * indexCount;

            // se copian los vértices sin modificar su posición; el desplazamiento se hace en el shader
            Array.Copy(sourceVertices, 0, vertices, vertexOffset, vertexCount);

            // se reutilizan los UV de la malla auxiliar para guardar la dirección del desplazamiento
            // todos los vértices de una copia tienen la misma dirección
            for (int v = 0; v < vertexCount; v++)
                offsets[vertexOffset + v] = Directions[copy];

            // se ajustan los índices para que cada triángulo apunte a los vértices de su propia copia
            for (int i = 0; i < indexCount; i++)
                indices[indexOffset + i] = sourceIndices[i] + vertexOffset;
        }

        // con los datos anteriores se crea y configura la nueva malla del contorno
        Mesh outlineMesh = new Mesh();
        outlineMesh.name = source.name + "_PixelOutline";
        // si hay demasiados vértices, se utilizan índices de 32 bits
        if (vertices.Length > 65535)
            outlineMesh.indexFormat = IndexFormat.UInt32;

        outlineMesh.vertices = vertices;
        outlineMesh.uv = offsets;
        // se agrupan todos los triángulos en una sola submalla y se conserva la caja original
        outlineMesh.SetTriangles(indices, 0, false);
        outlineMesh.bounds = source.bounds;
        // se envían los datos a la GPU y se libera la copia de CPU de la malla auxiliar
        outlineMesh.UploadMeshData(true);

        // se guarda la malla generada para reutilizarla y poder destruirla más adelante
        _createdMeshes.Add(source, outlineMesh);
        return outlineMesh;
    }

    // Muestra u oculta la máscara y las copias del objeto que forman su contorno
    public void SetHighlighted(bool highlighted)
    {
        foreach (OutlinePart part in _parts)
        {
            // sólo se muestra el contorno si el objeto está resaltado y su pieza original es visible
            bool visible = highlighted && part.Source != null &&
                part.Source.enabled && part.Source.gameObject.activeInHierarchy;

            if (part.Mask != null)
                part.Mask.enabled = visible;

            foreach (MeshRenderer visual in part.Visuals)
                if (visual != null)
                    visual.enabled = visible;
        }
    }

    // Apaga el efecto al desactivarse el componente
    private void OnDisable()
    {
        SetHighlighted(false);
    }

    // Limpieza de todos los elementos auxiliares que se han creado al destruirse
    private void OnDestroy()
    {
        foreach (OutlinePart part in _parts)
        {
            if (part.Mask != null)
                Destroy(part.Mask.gameObject);

            foreach (MeshRenderer visual in part.Visuals)
                if (visual != null)
                    Destroy(visual.gameObject);
        }

        // las mallas originales no se destruyen, sólo las copias que se han creado
        foreach (Mesh mesh in _createdMeshes.Values)
            if (mesh != null)
                Destroy(mesh);
    }
}
