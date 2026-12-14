
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponManager : MonoBehaviour
{
	private GrabbableObject[] weapons;
	private FireModeStateMachine[] stateMachines;

	private BulletPoolManager bulletPool;

	private void Start()
	{
		weapons = FindObjectsByType<GrabbableObject>(
			FindObjectsSortMode.None
		);

		bulletPool = FindFirstObjectByType<BulletPoolManager>();

		stateMachines = new FireModeStateMachine[weapons.Length];

		// Create an independent firing state machine for each weapon.
		for (int i = 0; i < weapons.Length; i++)
		{
			WeaponDefinition definition = weapons[i].Definition;

			if (definition == null)
				continue;

			WeaponSettings settings = definition.settings;

			stateMachines[i] = new FireModeStateMachine(
				definition.defaultFireMode,
				settings.roundsPerMinute,
				settings.burstCount,
				settings.magazineSize
			);
		}
	}


	private void Update()
	{
		Mouse mouse = Mouse.current;
		Keyboard keyboard = Keyboard.current;

		if (mouse == null)
			return;

		for (int i = 0; i < weapons.Length; i++)
		{
			GrabbableObject weapon = weapons[i];

			if (weapon == null || !weapon.IsGrabbed)
				continue;

			FireModeStateMachine state = stateMachines[i];

			if (state == null)
			{
				Debug.LogError("Weapon has no firing state machine: " + weapon.name);
				return;
			}

			bool trigger = state.Mode == FireMode.Semi
				? mouse.leftButton.wasPressedThisFrame
				: mouse.leftButton.isPressed;

			if (trigger)
			{
				Debug.Log("Fire input detected for: " + weapon.name);

				if (state.TryFire(Time.time))
				{
					Debug.Log("Fire mode accepted shot: " + weapon.name);

					weapon.Fire(bulletPool);
					state.OnShotTriggered();
				}
				else
				{
					Debug.LogWarning("Shot rejected. Check ammo, reload or fire rate.");
				}
			}

			if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
			{
				state.StartReload();
				state.FinishReload();
				Debug.Log("Weapon reloaded: " + weapon.name);
			}

			if (keyboard != null && keyboard.jKey.wasPressedThisFrame)
			{
				state.SimulateJam();
				Debug.Log("Weapon jammed: " + weapon.name);
			}

			break;
		}
	}

}
