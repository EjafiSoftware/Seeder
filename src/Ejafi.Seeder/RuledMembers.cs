using System.Reflection;
using Ejafi.Lookalike;

namespace Ejafi.Seeder;

internal sealed class RuledMembers
{
    private const int ProbeSeed = 0;

    private readonly IReadOnlyList<string> _unruledNames;

    private RuledMembers(IReadOnlyList<string> unruledNames)
    {
        _unruledNames = unruledNames;
    }

    public static RuledMembers Find<T>(Fake<T> recipe)
    {
        try
        {
            recipe.Strict().Make(new Fake(TimeProvider.System, ProbeSeed));
            return new RuledMembers([]);
        }
        catch (UnruledMembersException exception)
        {
            return new RuledMembers(exception.MemberNames);
        }
    }

    public bool Includes(PropertyInfo? member) =>
        member is { SetMethod: { IsPublic: true } } && !_unruledNames.Contains(member.Name);

    public bool Link(SeedForeignKey foreignKey) =>
        foreignKey.Columns.All(column => Includes(column.Member)) || Includes(foreignKey.Navigation);
}
