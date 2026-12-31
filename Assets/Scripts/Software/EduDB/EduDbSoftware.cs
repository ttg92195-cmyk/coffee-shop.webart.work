using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>EduDB (https://edudb.webart.work): students who look for work, the roles of a business and what to learn for them.</summary>
	public sealed class EduDbSoftware : HiringSoftware
	{
		public override string Id => "edudb";
		public override string Name => "EduDB";
		public override string Kind => "Employees, jobs and learning";
		public override string About => "People who learn for a role and look for work now.";
		public override string Site => "https://edudb.webart.work";
		public override IReadOnlyDictionary<string, string> Ukrainian => EduDbTexts.Ukrainian;
	}
}
