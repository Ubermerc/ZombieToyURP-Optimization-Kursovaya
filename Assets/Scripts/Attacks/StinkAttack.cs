//This script handles the stink attack. The stink attack is an area of effect (AoE) attack with a long cooldown. When fired, this attack
//launches a projectile that will explode and target all of the enemies in a radius, forcing them to run away. This attack only 
//fires when you release the trigger.

using UnityEngine;

public class StinkAttack : MonoBehaviour
{
	static readonly int TintColorId = Shader.PropertyToID("_TintColor");
	[Header("Weapon Specs")]
	public float Cooldown = 5f;								//Cooldown of the attack

	[SerializeField] float range = 5f;						//Range of the attack

	[Header("Weapon References")]
	[SerializeField] StinkProjectile stinkProjectile;		//Reference to the stink projectile
	[SerializeField] Renderer targetReticule;				//Reference to the targetting reticule

	[Header("Reticule Colors")]
	[SerializeField] Color invalidTargetTint = Color.red;   //Color of invalid targets           
	[SerializeField] Color notReadyTint = Color.yellow;     //Color when the attack isn't ready           
	[SerializeField] Color readyTint = Color.green;			//Color of a valid target

	float timeOfLastAttack = -10f;							//The time when the attack was last made, initialized with a dummy value
	Vector3 targetPosition;									//The position of a target
	bool inRange = false;									//Is the target in range of the attack?
	float rangeSqr;
	MaterialPropertyBlock propBlock;
	Color lastTintColor;
	bool hasTintColor;

	void Awake()
	{
		rangeSqr = range * range;
		propBlock = new MaterialPropertyBlock();
	}

	//Called from PlayerAttack script
	public void Fire()
	{
		//If the target is in range, launch the projectile
		if(inRange)
			LaunchProjectile();
	}

	void Update()
	{
		//Assume the target isn't in range
		inRange = false;
		//If we don't have a MouseLocation script in the scene or if the position of the mouse isn't valid, leave Update()
		if (MouseLocation.Instance == null || !MouseLocation.Instance.IsValid)
			return;

		//Grab the current position of the mouse
		targetPosition = MouseLocation.Instance.MousePosition;
		//Compare squared distance to avoid per-frame sqrt
		if ((targetPosition - transform.position).sqrMagnitude <= rangeSqr)
			inRange = true;

		UpdateReticule();
	}

	//This method updates the position and color of the reticule
	void UpdateReticule()
	{
		//Place the reticule where the mouse is
		targetReticule.transform.position = targetPosition;

		Color desiredTint;
		if (!inRange)
			desiredTint = invalidTargetTint;
		else if (timeOfLastAttack + Cooldown > Time.time)
			desiredTint = notReadyTint;
		else
			desiredTint = readyTint;

		if (!hasTintColor || desiredTint != lastTintColor)
		{
			lastTintColor = desiredTint;
			hasTintColor = true;
			targetReticule.GetPropertyBlock(propBlock);
			propBlock.SetColor(TintColorId, desiredTint);
			targetReticule.SetPropertyBlock(propBlock);
		}
	}

	//This method launches the projectile
	void LaunchProjectile()
	{
		//record the time of the attack
		timeOfLastAttack = Time.time;
		//Turn the projectile on
		stinkProjectile.gameObject.SetActive(true);
		//Send the projectile on its way towards the target
		stinkProjectile.StartPath(transform.position, targetPosition);
	}
}
