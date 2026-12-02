using System;
using UnityEngine;
using UnityEngine.Events;
    
public class PlayerCollector : MonoBehaviour {
    [Header("Coletáveis")]
    [SerializeField] private int collectedAmount = 0;
    
    // Propriedade pública para consultar a quantidade atual
    public int CollectedAmount => collectedAmount;
    
    public UnityEvent<int> onCollectChanged;
    public event Action<int> OnItemCollected;
    
    public void AddCollectible(int amount = 1){
        collectedAmount += amount;
    
        onCollectChanged?.Invoke(collectedAmount);
        OnItemCollected?.Invoke(amount);
    }
}