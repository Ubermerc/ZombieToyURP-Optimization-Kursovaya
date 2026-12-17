//This script handles the stink hit "splash" attack (splash attack is a term meaning the attack hits all enemies in a radius, or "splashes" all over an area). The splash hit
//will play a graphical effect and cause enemies in the area to go running from the player.

using System.Collections;
using UnityEngine;

public class StinkHit : MonoBehaviour
{
	const int MaxHitEnemies = 32;

	[SerializeField] float explosionRadius = 3f;	//Radius of the explosion
	[SerializeField] float explosionDuration = 4f;	//How long the explosion effect plays
	[SerializeField] LayerMask whatIsShootable;		//LayerMask determining what this explosion can effectr

	readonly Collider[] enemiesHit = new Collider[MaxHitEnemies];
	readonly EnemyMovement[] affectedEnemies = new EnemyMovement[MaxHitEnemies];
	int affectedCount;
	WaitForSeconds explosionDelay;

	void Awake()
	{
		explosionDelay = new WaitForSeconds(explosionDuration);
	}

	//When this game object is enabled, it immediately explodes using NonAlloc physics and cached components
	void OnEnable()
	{
		int hitCount = Physics.OverlapSphereNonAlloc(transform.position, explosionRadius, enemiesHit, whatIsShootable);
		affectedCount = 0;

		for (int i = 0; i < hitCount; i++)
		{
			if (EnemyComponentCache.TryGetMovement(enemiesHit[i], out EnemyMovement enemyMovement))
			{
				enemyMovement.Runaway();
				affectedEnemies[affectedCount++] = enemyMovement;
			}
			enemiesHit[i] = null;
		}

		StartCoroutine(StopExplodingAfterDelay());
	}

	IEnumerator StopExplodingAfterDelay()
	{
		yield return explosionDelay;
		StopExploding();
	}

	//This method tells enemies that were hit to stop running away without repeat GetComponent calls
	void StopExploding()
	{
		for (int i = 0; i < affectedCount; i++)
		{
			if (affectedEnemies[i] != null)
			{
				affectedEnemies[i].ComeBack();
				affectedEnemies[i] = null;
			}
		}
		affectedCount = 0;
		gameObject.SetActive(false);
	}
}
