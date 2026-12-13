namespace Valentina_Clear.ViewModels.Productos
{
    public class PagerVM
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalItems { get; set; }

        public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);

        public bool HasPrev => Page > 1;
        public bool HasNext => Page < TotalPages;

        public int StartItem => TotalItems == 0 ? 0 : ((Page - 1) * PageSize) + 1;
        public int EndItem => Math.Min(Page * PageSize, TotalItems);

        public void Clamp()
        {
            if (Page < 1) Page = 1;
            if (TotalPages > 0 && Page > TotalPages) Page = TotalPages;
        }
    }
}
