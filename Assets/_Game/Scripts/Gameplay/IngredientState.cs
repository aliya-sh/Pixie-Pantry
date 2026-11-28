/// <summary>Where an ingredient is in its life.</summary>
public enum IngredientState
{
    InCrate, // sitting in a crate on the shelf
    Queued,  // released, waiting above the Drop Gate for an empty slot
    OnLoop,  // riding a slot of the Ribbon Loop
    Hopping  // jumping into a bowl or the compost; nobody else moves it
}
