using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibVLCSharpLg.entity
{
    public class SysUser
    {
        public string sub { get; set; }
        public string iss { get; set; }
        public bool active { get; set; }
        public string token_type { get; set; }
        public string client_id { get; set; }
        public string access_token { get; set; }
        public string refresh_token { get; set; }
        public List<string> aud { get; set; }
        public string license { get; set; }
        public double nbf { get; set; }
        public int user_id { get; set; }
        public List<string> scope { get; set; }
        public double exp { get; set; }
        public int expires_in { get; set; }
        public double iat { get; set; }
        public string jti { get; set; }
        public string username { get; set; }
        public string password { get; set; }

    }
}
