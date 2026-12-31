namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// A service where people look for work. Each one has its own people. The game makes them up from the day and the id of the service,
	/// so the same day always shows the same ones: they are never real persons.
	/// </summary>
	public abstract class HiringSoftware : GameSoftware
	{
		/// <summary>False for a role that nobody looks for there. Ids are in <see cref="RoleIds"/>.</summary>
		public virtual bool Knows(string roleId) => true;
	}
}
