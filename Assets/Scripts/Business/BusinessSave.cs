using ITKamianets.Engine.Save;
using Newtonsoft.Json.Linq;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Keeps the company on this device. A damaged save falls back to the one before it; a save of a newer game version is never overwritten.</summary>
	public sealed class BusinessSave
	{
		public const string GameId = "coffee-shop";
		const string Slot = "business";
		/// <summary>1 was one shop, 2 is a company with one or two.</summary>
		const int PayloadVersion = 2;

		readonly SaveStore _store;

		/// <param name="directory">Where the save goes; the persistent data path when null (tests pass their own).</param>
		public BusinessSave(string directory = null)
		{
			_store = new SaveStore(GameId, directory, true);
		}

		/// <summary>False when the newest save must not be overwritten (it comes from a newer version of the game).</summary>
		public bool CanWrite { get; private set; } = true;

		public CompanyState LoadOrNew()
		{
			var result = _store.Load(Slot, PayloadVersion, Migrate);
			if (result.Ok) return result.Value;
			if (result.Status == SaveStatus.NotFound) return New();
			if (result.Status == SaveStatus.Corrupt)
			{
				var backup = _store.LoadBackup(Slot, PayloadVersion, Migrate);
				return backup.Ok ? backup.Value : New();
			}
			CanWrite = false;
			return New();
		}

		static CompanyState New() => new CompanyState { Shops = { new BusinessState() } };

		static CompanyState Migrate(JToken payload, int version) => new CompanyState { Shops = { payload.ToObject<BusinessState>() } };

		public bool Write(CompanyState state) => CanWrite && _store.Save(Slot, state, PayloadVersion) == SaveStatus.Ok;

		public void Delete() => _store.Delete(Slot);
	}
}
