using Unity.Entities;
namespace Grimoire.Utilities;
internal static class EntityExtensions
{
    internal static bool Has<T>(this Entity e, EntityManager em) where T : struct => e != Entity.Null && em.Exists(e) && em.HasComponent<T>(e);
    internal static T Read<T>(this Entity e, EntityManager em) where T : struct => em.GetComponentData<T>(e);
}
