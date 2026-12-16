using UnityEngine;

public class Taser : MonoBehaviour
{
    public GameObject TaserEmpt;
    public GameObject Player;
    public bool usado = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    

    // Update is called once per frame
    void Update()
    {
        if (this.gameObject.transform.IsChildOf(Player.transform)) 
        {
            if (usado == false)
            {
                TaserEmpt.SetActive(true);
            }
        }
        else
        {
            TaserEmpt.SetActive(false);
        }
    }
    public void Usar() 
    {
        usado = true;
        TaserEmpt.SetActive(false);
    }
}
