using System.Collections.Generic;
using UnityEngine;

// Lightweight static registry that caches enemy component references by Collider and Transform,
// eliminating repeated GetComponent<T>() calls during combat raycasts, triggers, and AoE explosions.
public static class EnemyComponentCache
{
	public readonly struct Entry
	{
		public readonly EnemyHealth Health;
		public readonly EnemyMovement Movement;
		public readonly EnemyAttack Attack;

		public Entry(EnemyHealth health, EnemyMovement movement, EnemyAttack attack)
		{
			Health = health;
			Movement = movement;
			Attack = attack;
		}
	}

	static readonly Dictionary<Collider, Entry> byCollider = new Dictionary<Collider, Entry>(64);
	static readonly Dictionary<Transform, Entry> byTransform = new Dictionary<Transform, Entry>(64);

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetStaticState()
	{
		byCollider.Clear();
		byTransform.Clear();
	}

	public static void Register(Collider col, Transform tr, EnemyHealth health, EnemyMovement movement, EnemyAttack attack)
	{
		Entry entry = new Entry(health, movement, attack);
		if (col != null)
			byCollider[col] = entry;
		if (tr != null)
			byTransform[tr] = entry;
	}

	public static void Unregister(Collider col, Transform tr)
	{
		if (col != null)
			byCollider.Remove(col);
		if (tr != null)
			byTransform.Remove(tr);
	}

	public static bool TryGetHealth(Collider col, out EnemyHealth health)
	{
		if (col != null && byCollider.TryGetValue(col, out Entry entry))
		{
			health = entry.Health;
			return health != null;
		}
		health = col != null ? col.GetComponent<EnemyHealth>() : null;
		return health != null;
	}

	public static bool TryGetMovement(Collider col, out EnemyMovement movement)
	{
		if (col != null && byCollider.TryGetValue(col, out Entry entry))
		{
			movement = entry.Movement;
			return movement != null;
		}
		movement = col != null ? col.GetComponent<EnemyMovement>() : null;
		return movement != null;
	}

	public static bool TryGetAttack(Transform tr, out EnemyAttack attack)
	{
		if (tr != null && byTransform.TryGetValue(tr, out Entry entry))
		{
			attack = entry.Attack;
			return attack != null;
		}
		attack = tr != null ? tr.GetComponent<EnemyAttack>() : null;
		return attack != null;
	}

	public static bool TryGetHealth(Transform tr, out EnemyHealth health)
	{
		if (tr != null && byTransform.TryGetValue(tr, out Entry entry))
		{
			health = entry.Health;
			return health != null;
		}
		health = tr != null ? tr.GetComponent<EnemyHealth>() : null;
		return health != null;
	}
}
