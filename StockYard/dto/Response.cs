namespace StockYard.dto
{
    public class Response<T>
    {

        public int code { get; set; }
        public string msg { get; set; }
        public T data { get; set; }

        public bool ok { get; set; }
    }

    public class Response
    {

        public int code { get; set; }
        public string msg { get; set; }
        public bool Data { get; set; }

        public bool ok { get; set; }
    }
}
