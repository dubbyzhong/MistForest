namespace MistForestCore.Utils
{
    public interface ITryIntoStruct<T>
        where T : struct
    {
        public T? TryInto();
    }

    public interface ITryIntoClass<T>
        where T : class
    {
        public T? TryInto();
    }

    public interface IInto<T>
    {
        public T Into();
    }

    public interface IFrom<T, U>
        where T : IFrom<T, U>
    {
        public T From(U t);
    }
}
