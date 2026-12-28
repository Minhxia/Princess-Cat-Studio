using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.Events;

[DisallowMultipleComponent]

// Clase que controla la salida de Cleo de debajo del cuadro donde está escondida.
public class CleoPainting : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private ChildCompanion _cleo;
    [SerializeField] private Transform _cleoExitPoint;
    [SerializeField] private Transform _father;  // jugador
    [SerializeField] private CluePanelUI _cluePanel;

    [Header("Message")]
    [SerializeField] private string _message = "CLEO: Daddy...?";
    [SerializeField, Min(0.1f)] private float _messageDuration = 2f;
    [SerializeField] private UnityEvent _onDialogue = new UnityEvent();

    [Header("Exit")]
    [SerializeField, Min(0.01f)] private float _navMeshSampleDistance = 0.35f;
    [SerializeField, Min(0.1f)] private float _maxExitTime = 8f;

    private InteractableItem _paintingInteraction;
    private NavMeshAgent _cleoAgent;
    private NavMeshPath _exitPath;
    private CapsuleCollider _cleoInteractionCollider;
    private bool _started;
    #endregion

    private void Awake()
    {
        _paintingInteraction = GetComponent<InteractableItem>();

        if (_cleo == null)
        {
            Debug.LogError("[CleoPainting] Asigna a Cleo en el Inspector.", this);
            return;
        }

        // componentes necesarios de Cleo
        _cleoAgent = _cleo.GetComponent<NavMeshAgent>();
        _cleoInteractionCollider = _cleo.GetComponent<CapsuleCollider>();
        _exitPath = new NavMeshPath();

        // mientras esté escondida, no se puede interactuar con ella
        if (_cleoInteractionCollider != null)
            _cleoInteractionCollider.enabled = false;
    }

    #region Interaction
    // Interacción del jugador con el cuadro
    public void OnInteract()
    {
        // si la secuencia ya ha comenzado, sale
        if (_started || !isActiveAndEnabled || Time.timeScale <= 0f)
            return;

        if (!_cleoAgent.isOnNavMesh)
        {
            Debug.LogWarning("[CleoPainting] Cleo debe empezar sobre el NavMesh.", this);
            return;
        }

        // el punto de salida de Cleo tiene que estar sobre el NavMesh
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _cleoAgent.agentTypeID,
            areaMask = _cleoAgent.areaMask
        };
        // se busca un punto navegable
        if (!NavMesh.SamplePosition(_cleoExitPoint.position, out NavMeshHit hit,
                _navMeshSampleDistance, filter))
        {
            Debug.LogWarning("[CleoPainting] CleoExitPoint no está sobre el NavMesh.", this);
            return;
        }
        // y se calcula la ruta
        if (!_cleoAgent.CalculatePath(hit.position, _exitPath) ||
                _exitPath.status != NavMeshPathStatus.PathComplete)
        {
            Debug.LogWarning("[CleoPainting] Cleo no tiene un camino hasta la salida.", this);
            return;
        }

        // se muestra el mensaje de Cleo
        if (!_cluePanel.ShowTemporaryClue(_message, _messageDuration))
            return;

        // a partir de aquí, Cleo comienza a salir de su escondite
        _started = true;

        // se reproduce la voz de Cleo
        _onDialogue?.Invoke();
        
        _paintingInteraction.SetInteractionEnabled(false);

        if (_paintingInteraction.InteractionOutline != null)
            _paintingInteraction.InteractionOutline.SetHighlighted(false);

        StartCoroutine(Reveal());

    }

    // Corrutina para la secuencia de Cleo saliendo de su escondite
    private IEnumerator Reveal()
    {
        // antes de iniciar la secuencia, espera a que el panel se cierre
        yield return new WaitUntil(() => !_cluePanel.IsOpen);

        // en caso de que no pueda salir del cuadro
        if (!_cleoAgent.isOnNavMesh || !_cleoAgent.SetPath(_exitPath))
        {
            Debug.LogWarning("[CleoPainting] Cleo no ha podido iniciar la salida.", this);
            _started = false;
            yield break;
        }

        _cleoAgent.isStopped = false;
        float elapsed = 0f;

        // se espera un frame para que se actualice la distancia restante
        yield return null;
        // Cleo comienza la salida (si en el máximo de segundos no ha salido, se lanza un aviso)
        while (_cleoAgent.isOnNavMesh && elapsed < _maxExitTime)
        {
            // distancia restante al punto indicado
            float arrivalDistance = Mathf.Max(_cleoAgent.stoppingDistance + 0.05f, 0.1f);
            // se comprueba si Cleo ya no tiene camino y ha llegado
            if (!_cleoAgent.pathPending && _cleoAgent.remainingDistance <= arrivalDistance)
                break;

            // se comprueba si Cleo ya no tiene camino, pero aún así no ha llegado
            if (!_cleoAgent.pathPending && (!_cleoAgent.hasPath
                    || _cleoAgent.pathStatus != NavMeshPathStatus.PathComplete))
                break;

            elapsed += Time.deltaTime;  // recuento del tiempo
            yield return null;  // se espera otro fotograma para seguir
        }

        // indica si Cleo ha llegado al punto
        bool arrived = _cleoAgent.isOnNavMesh && !_cleoAgent.pathPending &&
            _cleoAgent.remainingDistance <= Mathf.Max(_cleoAgent.stoppingDistance + 0.05f, 0.1f);

        // en caso de salir del bucle sin haber alcanzado el punto de salida
        if (!arrived)
        {
            Debug.LogWarning("[CleoPainting] Cleo no ha llegado a CleoExitPoint.", this);
            _cleoAgent.isStopped = true;
            _started = false;
            yield break;
        }

        // si todo ha ido bien, el jugador ya puede darle la mano para que le acompañe
        _cleoAgent.isStopped = true;
        _cleoAgent.ResetPath();

        // Cleo se gira para mirar al jugador
        yield return _cleo.TurnToFace(_father);

        // finalmente se vuelve a activar su collider (lo que permite interactuar
        // con ella)
        _cleoInteractionCollider.enabled = true;
    }
    #endregion
}
