using UnityEngine;

// Las tarjetas y los botes comparten estas tres categorías.
public enum CategoriaResiduo
{
    NoReciclable,
    Organico,
    Reciclable
}

// Identifica cuáles botes del escenario cuentan como respuestas en la misión 2.
[DisallowMultipleComponent]
public sealed class BoteClasificacion : MonoBehaviour
{
    [SerializeField] private CategoriaResiduo categoria;

    public CategoriaResiduo Categoria => categoria;
}
