//This script handles the slime projectile. The slime projectile is a seeking attack, meaning it can't miss.
//Once the proctile reaches the target enemy, it attaches a slime debuff to the enemy

using UnityEngine;

public class SlimeProjectile : MonoBehaviour
{
	[Header("Projectile Properties")]
	[SerializeField] float speed = 20f;				//How fast the projectile moves
	[SerializeField] float projectileRadius = 1f;	//How wide the projectile is

	[Header("Projectile References")]
	[SerializeField] SlimeDebuff slimeDebuff;		//Reference to the slime debuff 
	[SerializeField] AVPlayer slimeHit;				//Reference to the AVPlayer (Audio Visual Player) on the slime hit game object

	Transform attackTarget;							//The target of this projectile
	bool isFlying;									//Is the proctile currently traveling?
	float projectileRadiusSqr;

	void Awake()
	{
		projectileRadiusSqr = projectileRadius * projectileRadius;
	}

	//When this game object in enabled, reset isFlying to false
	void OnEnable()
	{
		isFlying = false;
	}

	//Called from SlimeAttack script
	public void StartPath(Transform target)
	{
		//Set the target of this attack and start flying
		attackTarget = target;
		isFlying = true;
	}

	void Update()
	{
		//If projectile isn't flying, leave
		if (!isFlying)
			return;

		//If projectile has no target (maybe the enemy died while it was traveling) disable this projectile
		if(attackTarget == null)
		{
			gameObject.SetActive(false);
			return;
		}
		//Turn the projectile to face the target
		transform.LookAt(attackTarget);
		//Move towards the target
		transform.Translate(0f, 0f, speed * Time.deltaTime);
		//If the projectile is in range of the target, explode (avoiding sqrt)
		if ((transform.position - attackTarget.position).sqrMagnitude <= projectileRadiusSqr)
			Explode();
	}

	//This method handles disabling the projectile and applying a debuff to the target enemy
	void Explode()
	{
		//Projectile is no longer flying
		isFlying = false;
		//Move the slime hit to the target position
		slimeHit.transform.position = attackTarget.position;
		//Play the slime hit effect
		slimeHit.Play();
		//Get a cached reference to the enemy attack script
		if (EnemyComponentCache.TryGetAttack(attackTarget, out EnemyAttack enemy))
		{
			//...activate the slime debuff and attach it to the enemy
			slimeDebuff.gameObject.SetActive(true);
			slimeDebuff.AttachToEnemy(enemy);
		}
		//Turn this projectile off
		gameObject.SetActive(false);
	}
}
