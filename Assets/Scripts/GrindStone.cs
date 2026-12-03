using System;
using Project.Architecture;
using UnityEngine;

public class GrindStone : MonoBehaviour, IDamager
{
  private int _damage = 20;

  public int Damage
  {
    get { return _damage; } 
    
  }

  private void OnTriggerEnter2D(Collider2D other)
  {
    if (other == null)
    {
      return;
    }
    PlayerHealth player = other.gameObject.GetComponentInParent<PlayerHealth>();
    
    if (player == null) {return;}
    player.TakeDamage(_damage);
    
  }
}
