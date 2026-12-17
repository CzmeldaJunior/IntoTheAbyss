using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    public Image background;
    public Image preHp;
    public Image mainHp;


    public void SetHealth(float currentHp, float maxHp)
    {
        // GDD 4.5: the bar can also go up (healing), so only one lerp may run at a time.
        StopAllCoroutines();
        StartCoroutine(LerpHealth(currentHp / maxHp));
    }

    private IEnumerator LerpHealth(float target)
    {
        while (!Mathf.Approximately(mainHp.fillAmount, target))
        {
            mainHp.fillAmount = Mathf.MoveTowards(mainHp.fillAmount, target, 5f * Time.deltaTime);
            yield return null;
        }
    }
}
