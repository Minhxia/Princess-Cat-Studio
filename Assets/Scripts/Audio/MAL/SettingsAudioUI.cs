using UnityEngine;
using UnityEngine.UI;

public class SettingsAudioUI : MonoBehaviour
{
	[SerializeField] private Slider masterSlider;
	[SerializeField] private Slider musicaSlider;
	[SerializeField] private Slider efectosSlider;

	private void OnEnable()
	{
		if (AudioManager_ml.Instance == null) return;

		if (masterSlider != null)
		{
			// Reajusta el slider al valor que se tenía previamente, si es que había uno
			masterSlider.SetValueWithoutNotify(AudioManager_ml.Instance.VolumenMaster);
			// Limpia conexiones anteriores a esta
			masterSlider.onValueChanged.RemoveAllListeners(); 
			// Al cambiar el valor que se tiene se enchufa con la instancia existente de audioManager (como una teleoperadora antigua)
			masterSlider.onValueChanged.AddListener(AudioManager_ml.Instance.setVolumenMaster); 

		}

		if (musicaSlider != null)
		{

			musicaSlider.SetValueWithoutNotify(AudioManager_ml.Instance.VolumenMusica);
			musicaSlider.onValueChanged.RemoveAllListeners();
			musicaSlider.onValueChanged.AddListener(AudioManager_ml.Instance.setVolumenMusica);

		}

		if (efectosSlider != null)
		{
		
			efectosSlider.SetValueWithoutNotify(AudioManager_ml.Instance.VolumenEfectos);
			efectosSlider.onValueChanged.RemoveAllListeners();
			efectosSlider.onValueChanged.AddListener(AudioManager_ml.Instance.setVolumenEfectos);
		}
	}
}