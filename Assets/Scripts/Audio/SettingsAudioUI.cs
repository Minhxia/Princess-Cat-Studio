using UnityEngine;
using UnityEngine.UI;

public class SettingsAudioUI : MonoBehaviour
{
	[SerializeField] private Slider masterSlider;
	[SerializeField] private Slider musicaSlider;
	[SerializeField] private Slider efectosSlider;

	private void OnEnable()
	{
		if (AudioManager.Instance == null) return;

		if (masterSlider != null)
		{
			// Reajusta el slider al valor que se tenía previamente, si es que había uno
			masterSlider.SetValueWithoutNotify(AudioManager.Instance.VolumenMaster);
			// Limpia conexiones anteriores a esta
			masterSlider.onValueChanged.RemoveAllListeners(); 
			// Al cambiar el valor que se tiene se enchufa con la instancia existente de audioManager (como una teleoperadora antigua)
			masterSlider.onValueChanged.AddListener(AudioManager.Instance.setVolumenMaster); 

		}

		if (musicaSlider != null)
		{

			musicaSlider.SetValueWithoutNotify(AudioManager.Instance.VolumenMusica);
			musicaSlider.onValueChanged.RemoveAllListeners();
			musicaSlider.onValueChanged.AddListener(AudioManager.Instance.setVolumenMusica);

		}

		if (efectosSlider != null)
		{
		
			efectosSlider.SetValueWithoutNotify(AudioManager.Instance.VolumenEfectos);
			efectosSlider.onValueChanged.RemoveAllListeners();
			efectosSlider.onValueChanged.AddListener(AudioManager.Instance.setVolumenEfectos);
		}
	}
}