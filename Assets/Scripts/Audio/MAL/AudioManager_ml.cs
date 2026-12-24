using UnityEngine;
using System.Collections.Generic;

public class AudioManager_ml : MonoBehaviour
{
	public static AudioManager_ml Instance { get; private set; }

	// Muestra el nivel de alerta de los enemigos
	public enum nivelAlertaEnemigos
	{
		Normal = 1,
		Alerta = 2,
		Perseguir = 3
	}

	// Muestra en qué pantalla se está
	public enum estadoMenuJuego
	{
		EnJuego = 0,
		Inicio = 1,
		Pausa = 2,
		Ajustes = 3,
		Creditos = 4
	}

	// Se sepraan las pistas de audio en dos listas para tener uno con mayor prioridad que otro
	[Header("Música de ambiente")]
	[SerializeField] private AudioSource audioMusicaActual;
	[SerializeField] private AudioClip audioNormal;
	[SerializeField] private AudioClip audioAlerta;
	[SerializeField] private AudioClip audioPerseguir;
	// ------------------------------------------------------
	[SerializeField] private AudioClip audioInicio;
	[SerializeField] private AudioClip audioPausa; // ¿Cambiar este a la lista de juego?
	[SerializeField] private AudioClip audioAjustes; // Poner música de tienda
	[SerializeField] private AudioClip audioCreditos;

	[Header("Efectos de sonido")]
	[SerializeField] private AudioSource audioEfectos;
	[SerializeField] private AudioClip audioCogerObjeto;
	[SerializeField] private AudioClip audioSoltarObjeto;
	[SerializeField] private AudioClip sonidoBoton;
	[SerializeField] private AudioClip sonidoPausa;

	[Header("Volumen")]
	[SerializeField, Range(0f, 1f)] private float volumenMaster = 1f;
	[SerializeField, Range(0f, 1f)] private float volumenMusica = 1f;
	[SerializeField, Range(0f, 1f)] private float volumenEfectos = 1f;



	public float VolumenMaster => volumenMaster;
	public float VolumenMusica => volumenMusica;
	public float VolumenEfectos => volumenEfectos;

	private nivelAlertaEnemigos estadoEnemigosActual = nivelAlertaEnemigos.Normal;

	private estadoMenuJuego menuActual = estadoMenuJuego.EnJuego;


	// Diccionario que guarda el nivel de alerta de los enemigos por su ID
	private readonly Dictionary<EntityId, nivelAlertaEnemigos> estadosDeEnemigos = new Dictionary<EntityId, nivelAlertaEnemigos>();
	#region Música
	// El awake sirve para que el audio manager sobreviva entre escenas
	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		DontDestroyOnLoad(gameObject);

		if (audioEfectos != null) // Se utiliza para que el sonido de pausar/despausar se reproduzca independientemente del estado de pausa
		{
			audioEfectos.ignoreListenerPause = true;
		}
	}
	private void Start()
	{
		// Se activa el loop de serie
		if (audioMusicaActual != null)
		{
			audioMusicaActual.loop = true;
		}

		aplicarVolumen();
		actualizarAudio();

	}

	// Los enemigos notificarán al script cuando se cambie de estado de comportamiento
	public void enemyNewState(EntityId enemyId, nivelAlertaEnemigos newState)
	{
		// Cambia el valor de estado del enemigo
		estadosDeEnemigos[enemyId] = newState;
		recalcularEstadoGlobal();
	}

	// Lo pongo por sea caso
	public void eliminarEnemigo(EntityId enemyId)
	{
		if (estadosDeEnemigos.Remove(enemyId)) // Se pone en el if para que en el caso de que no se pueda eliminar no se actualice la lista
		{
			recalcularEstadoGlobal();
		}
	}

	// Guarda en que estado de juego se encuentra la partida
	public void setEstadoMenu(estadoMenuJuego nuevoMenu)
	{
		if (menuActual == nuevoMenu)
		{
			return;
		}

		menuActual = nuevoMenu;
		actualizarAudio();
		Debug.Log("El estado de juego ahora es: " + menuActual);
	}

	private void recalcularEstadoGlobal()
	{
		nivelAlertaEnemigos mayorPrioridad = nivelAlertaEnemigos.Normal;
		// Repasa los estados del diccionario para ver cual es el nuevo estado de mayor prioridad
		foreach (nivelAlertaEnemigos estadoEnemigo in estadosDeEnemigos.Values)
		{
			if (estadoEnemigo > mayorPrioridad)
			{
				mayorPrioridad = estadoEnemigo;
			}
		}
		estadoEnemigosActual = mayorPrioridad;

		// Solo cambia la música si se está en un menú con prioridad mayor
		if (menuActual == estadoMenuJuego.EnJuego)
		{
			actualizarAudio();
		}
	}

	private void actualizarAudio()
	{
		// Si se actualiza erroneamente no hace nada
		if (audioMusicaActual == null)
		{
			return;
		}


		AudioClip targetAudio;

		// Se hacen dos ramas para separar el audio de fuera de la partida
		// con el de dentro de la partida, y hacer que tengan distintas prioridades

		// 1 - En caso de NO estar jugando
		if (menuActual != estadoMenuJuego.EnJuego)
		{

			targetAudio = menuActual switch
			{
				estadoMenuJuego.Inicio => audioInicio,
				estadoMenuJuego.Pausa => audioPausa,
				estadoMenuJuego.Ajustes => audioAjustes,
				estadoMenuJuego.Creditos => audioCreditos,
				_ => audioInicio
			};
		}

		else
		// 2 - En caso de SÍ estar jugando
		{
			targetAudio = estadoEnemigosActual switch
			{
				nivelAlertaEnemigos.Normal => audioNormal,
				nivelAlertaEnemigos.Alerta => audioAlerta,
				nivelAlertaEnemigos.Perseguir => audioPerseguir,
				_ => audioNormal
			};
		}

		if (targetAudio != null)
		{

			if (audioMusicaActual.clip != targetAudio)
			{
				audioMusicaActual.Stop();
				audioMusicaActual.clip = targetAudio;
				audioMusicaActual.Play();
			}

		}else{
			audioMusicaActual.Stop();
			audioMusicaActual.clip = null;
			Debug.LogWarning("No se ha encontrado el audio para " + menuActual);
		}
	}

	public void resetearEstadosEnemigos()
	{
		estadosDeEnemigos.Clear();
		estadoEnemigosActual = nivelAlertaEnemigos.Normal;
		actualizarAudio();
	}

	#endregion

	#region Efectos de sonido

	public void reproducirCogerObjeto()
	{
		if (audioEfectos != null && audioCogerObjeto != null)
		{
			audioEfectos.PlayOneShot(audioCogerObjeto);
		}
	}

	public void reproducirSoltarObjeto()
	{
		if (audioEfectos != null && audioSoltarObjeto != null)
		{
			audioEfectos.PlayOneShot(audioSoltarObjeto);
		}
	}

	public void reproducirSonidoBoton()
	{
		if (audioEfectos == null || sonidoBoton == null) return;

		aplicarVolumen();
		audioEfectos.PlayOneShot(sonidoBoton);
	}

	public void reproducirSonidoPausa()
	{
		if (audioEfectos == null || sonidoPausa == null) return;


		aplicarVolumen();
		audioEfectos.PlayOneShot(sonidoPausa);

	}

	#endregion

	#region Volumen

	public void setVolumenMaster(float nuevoVolumen)
	{
		volumenMaster = Mathf.Clamp01(nuevoVolumen); // Se asegura de que el valor dado no se salga del rano de 0 a 1
		aplicarVolumen();

		Debug.Log("Nuevo master: " + volumenMaster);
	}

	public void setVolumenMusica(float nuevoVolumen)
	{
		volumenMusica = Mathf.Clamp01(nuevoVolumen); // Se asegura de que el valor dado no se salga del rano de 0 a 1
		aplicarVolumen();
	}

	public void setVolumenEfectos(float nuevoVolumen)
	{
		volumenEfectos = Mathf.Clamp01(nuevoVolumen); // Se asegura de que el valor dado no se salga del rano de 0 a 1
		aplicarVolumen();
	}

	private void aplicarVolumen()
	{
		if (audioMusicaActual != null)
		{
			audioMusicaActual.volume = volumenMusica * volumenMaster;
		}

		if (audioEfectos != null)
		{
			audioEfectos.volume = volumenEfectos * volumenMaster;
		}
	}

	#endregion

	// audioManager.enemyNewState(gameObject.GetInstanceID(), AudioManager.nivelAlertaEnemigos.Alerta);

	// audioManager.setEstadoMenu(AudioManager.estadoMenuJuego.Pausa);
}