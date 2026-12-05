using System;

namespace IcomRigControl.Services.Satellites;

/// <summary>
/// A position/velocity state in the TEME (True Equator, Mean Equinox) inertial frame,
/// kilometers and kilometers/second, as produced by SGP4.
/// </summary>
public readonly record struct TemeState(
    double X, double Y, double Z,       // position, km
    double Vx, double Vy, double Vz);   // velocity, km/s

/// <summary>
/// Near-earth SGP4 orbital propagator. Ported faithfully from the Vallado / python-sgp4
/// reference implementation (sgp4init + sgp4 + _initl), WGS72 gravity constants. Pure
/// computation — no I/O. Constructed from a <see cref="Tle"/>; call <see cref="Propagate"/>
/// with minutes-since-epoch to get the TEME state.
///
/// DEEP SPACE IS NOT IMPLEMENTED. SGP4's deep-space companion (SDP4) is a large, separate
/// algorithm needed only for orbits with a period of 225 minutes or more. Essentially all
/// workable amateur satellites are low-earth-orbit (near-earth). A deep-space TLE throws
/// <see cref="NotSupportedException"/> rather than returning silently-wrong numbers.
///
/// Verified against the official SGP4-VER test vectors (sats 00005, 06251, 28057) in the
/// test suite, matching the reference position to sub-meter and velocity to mm/s.
/// </summary>
public sealed class Sgp4Propagator
{
    // WGS72 gravity constants (getgravconst, whichconst = 'wgs72').
    private const double Mu = 398600.8;              // km^3/s^2
    private const double RadiusEarthKm = 6378.135;   // km
    private const double J2 = 0.001082616;
    private const double J3 = -0.00000253881;
    private const double J4 = -0.00000165597;
    private static readonly double Xke = 60.0 / Math.Sqrt(RadiusEarthKm * RadiusEarthKm * RadiusEarthKm / Mu);
    private static readonly double J3oj2 = J3 / J2;

    private const double TwoPi = 2.0 * Math.PI;
    private const double Deg2Rad = Math.PI / 180.0;
    private const double X2o3 = 2.0 / 3.0;

    public Tle Tle { get; }

    // --- satrec fields set by sgp4init ---
    private readonly double _bstar;
    private readonly double _ecco;
    private readonly double _argpo;
    private readonly double _inclo;
    private readonly double _mo;
    private readonly double _no_unkozai;   // kozai-corrected mean motion (rad/min)
    private readonly double _nodeo;

    private readonly double _cc1, _cc4, _cc5;
    private readonly double _d2, _d3, _d4;
    private readonly double _delmo, _eta, _argpdot, _omgcof;
    private readonly double _sinmao, _t2cof, _t3cof, _t4cof, _t5cof;
    private readonly double _x1mth2, _mdot, _nodedot, _xlcof, _xmcof, _nodecf;
    private readonly double _aycof, _con41;

    private readonly bool _isimp;
    private readonly double _gsto;

    /// <summary>The kozai-corrected mean motion in radians/minute (near-earth "no").</summary>
    public double MeanMotionRadPerMin => _no_unkozai;

    public Sgp4Propagator(Tle tle)
    {
        Tle = tle ?? throw new ArgumentNullException(nameof(tle));
        if (tle.IsDeepSpace)
            throw new NotSupportedException(
                $"'{tle.Name}' is a deep-space orbit (period {tle.PeriodMinutes:F0} min >= 225). " +
                "This propagator implements near-earth SGP4 only.");

        _bstar = tle.BStar;
        _ecco = tle.Eccentricity;
        _argpo = tle.ArgPerigeeRad;
        _inclo = tle.InclinationRad;
        _mo = tle.MeanAnomalyRad;
        _nodeo = tle.RaanRad;
        double no_kozai = tle.MeanMotionRadPerMin;

        // ---- _initl: de-kozai the mean motion, derive semi-major axis ----
        double eccsq = _ecco * _ecco;
        double omeosq = 1.0 - eccsq;
        double rteosq = Math.Sqrt(omeosq);
        double cosio = Math.Cos(_inclo);
        double cosio2 = cosio * cosio;

        double ak = Math.Pow(Xke / no_kozai, X2o3);
        double d1 = 0.75 * J2 * (3.0 * cosio2 - 1.0) / (rteosq * omeosq);
        double del = d1 / (ak * ak);
        double adel = ak * (1.0 - del * del - del * (1.0 / 3.0 + 134.0 * del * del / 81.0));
        del = d1 / (adel * adel);
        _no_unkozai = no_kozai / (1.0 + del);

        double ao = Math.Pow(Xke / _no_unkozai, X2o3);
        double sinio = Math.Sin(_inclo);
        double po = ao * omeosq;
        double con42 = 1.0 - 5.0 * cosio2;
        _con41 = -con42 - cosio2 - cosio2;   // 3*cosio2 - 1 form
        _x1mth2 = 1.0 - cosio2;

        // GMST at epoch.
        _gsto = GsTime(tle.JulianEpoch);

        // ---- sgp4init: the near-earth constants ----
        double ss = 78.0 / RadiusEarthKm + 1.0;
        double qzms2t = Math.Pow((120.0 - 78.0) / RadiusEarthKm, 4.0);

        double rp = ao * (1.0 - _ecco);        // perigee (earth radii)
        double perige = (rp - 1.0) * RadiusEarthKm;  // km above surface

        // adjust s and qoms for low perigee
        double sfour = ss;
        double qzms24 = qzms2t;
        if (perige < 156.0)
        {
            double sfourKm = perige - 78.0;
            if (perige < 98.0) sfourKm = 20.0;
            qzms24 = Math.Pow((120.0 - sfourKm) / RadiusEarthKm, 4.0);
            sfour = sfourKm / RadiusEarthKm + 1.0;
        }
        double pinvsq = 1.0 / (po * po);

        double tsi = 1.0 / (ao - sfour);
        _eta = ao * _ecco * tsi;
        double etasq = _eta * _eta;
        double eeta = _ecco * _eta;
        double psisq = Math.Abs(1.0 - etasq);
        double coef = qzms24 * Math.Pow(tsi, 4.0);
        double coef1 = coef / Math.Pow(psisq, 3.5);
        double cc2 = coef1 * _no_unkozai * (ao * (1.0 + 1.5 * etasq + eeta * (4.0 + etasq))
            + 0.375 * J2 * tsi / psisq * _con41 * (8.0 + 3.0 * etasq * (8.0 + etasq)));
        _cc1 = _bstar * cc2;

        double cc3 = 0.0;
        if (_ecco > 1.0e-4)
            cc3 = -2.0 * coef * tsi * J3oj2 * _no_unkozai * sinio / _ecco;
        _x1mth2 = 1.0 - cosio2;
        _cc4 = 2.0 * _no_unkozai * coef1 * ao * omeosq *
            (_eta * (2.0 + 0.5 * etasq) + _ecco * (0.5 + 2.0 * etasq)
             - J2 * tsi / (ao * psisq) *
               (-3.0 * _con41 * (1.0 - 2.0 * eeta + etasq * (1.5 - 0.5 * eeta))
                + 0.75 * _x1mth2 * (2.0 * etasq - eeta * (1.0 + etasq)) * Math.Cos(2.0 * _argpo)));
        _cc5 = 2.0 * coef1 * ao * omeosq * (1.0 + 2.75 * (etasq + eeta) + eeta * etasq);

        double cosio4 = cosio2 * cosio2;
        double temp1 = 1.5 * J2 * pinvsq * _no_unkozai;
        double temp2 = 0.5 * temp1 * J2 * pinvsq;
        double temp3 = -0.46875 * J4 * pinvsq * pinvsq * _no_unkozai;

        _mdot = _no_unkozai + 0.5 * temp1 * rteosq * _con41
            + 0.0625 * temp2 * rteosq * (13.0 - 78.0 * cosio2 + 137.0 * cosio4);
        _argpdot = -0.5 * temp1 * con42
            + 0.0625 * temp2 * (7.0 - 114.0 * cosio2 + 395.0 * cosio4)
            + temp3 * (3.0 - 36.0 * cosio2 + 49.0 * cosio4);
        double xhdot1 = -temp1 * cosio;
        _nodedot = xhdot1 + (0.5 * temp2 * (4.0 - 19.0 * cosio2)
            + 2.0 * temp3 * (3.0 - 7.0 * cosio2)) * cosio;
        _omgcof = _bstar * cc3 * Math.Cos(_argpo);
        _xmcof = 0.0;
        if (_ecco > 1.0e-4)
            _xmcof = -X2o3 * coef * _bstar / eeta;
        _nodecf = 3.5 * omeosq * xhdot1 * _cc1;
        _t2cof = 1.5 * _cc1;

        if (Math.Abs(cosio + 1.0) > 1.5e-12)
            _xlcof = -0.25 * J3oj2 * sinio * (3.0 + 5.0 * cosio) / (1.0 + cosio);
        else
            _xlcof = -0.25 * J3oj2 * sinio * (3.0 + 5.0 * cosio) / 1.5e-12;
        _aycof = -0.5 * J3oj2 * sinio;

        double delmotemp = 1.0 + _eta * Math.Cos(_mo);
        _delmo = delmotemp * delmotemp * delmotemp;
        _sinmao = Math.Sin(_mo);

        // isimp: simple (drag-only) propagation when perigee is very low
        _isimp = false;
        _d2 = _d3 = _d4 = 0.0;
        _t3cof = _t4cof = _t5cof = 0.0;

        if (rp < 220.0 / RadiusEarthKm + 1.0)
        {
            _isimp = true;
        }
        else
        {
            double cc1sq = _cc1 * _cc1;
            _d2 = 4.0 * ao * tsi * cc1sq;
            double temp = _d2 * tsi * _cc1 / 3.0;
            _d3 = (17.0 * ao + sfour) * temp;
            _d4 = 0.5 * temp * ao * tsi * (221.0 * ao + 31.0 * sfour) * _cc1;
            _t3cof = _d2 + 2.0 * cc1sq;
            _t4cof = 0.25 * (3.0 * _d3 + _cc1 * (12.0 * _d2 + 10.0 * cc1sq));
            _t5cof = 0.2 * (3.0 * _d4 + 12.0 * _cc1 * _d3 + 6.0 * _d2 * _d2
                + 15.0 * cc1sq * (2.0 * _d2 + cc1sq));
        }
    }

    /// <summary>
    /// Propagate to <paramref name="tsinceMinutes"/> minutes after the TLE epoch and
    /// return the TEME position/velocity (km, km/s).
    /// </summary>
    public TemeState Propagate(double tsinceMinutes)
    {
        double t = tsinceMinutes;

        // secular gravity and atmospheric drag
        double xmdf = _mo + _mdot * t;
        double argpdf = _argpo + _argpdot * t;
        double nodedf = _nodeo + _nodedot * t;
        double argpm = argpdf;
        double mm = xmdf;
        double t2 = t * t;
        double nodem = nodedf + _nodecf * t2;
        double tempa = 1.0 - _cc1 * t;
        double tempe = _bstar * _cc4 * t;
        double templ = _t2cof * t2;

        if (!_isimp)
        {
            double delomg = _omgcof * t;
            double delmtemp = 1.0 + _eta * Math.Cos(xmdf);
            double delm = _xmcof * (delmtemp * delmtemp * delmtemp - _delmo);
            double temp = delomg + delm;
            mm = xmdf + temp;
            argpm = argpdf - temp;
            double t3 = t2 * t;
            double t4 = t3 * t;
            tempa = tempa - _d2 * t2 - _d3 * t3 - _d4 * t4;
            tempe = tempe + _bstar * _cc5 * (Math.Sin(mm) - _sinmao);
            templ = templ + _t3cof * t3 + t4 * (_t4cof + t * _t5cof);
        }

        double nm = _no_unkozai;
        double em = _ecco;
        double inclm = _inclo;

        double am = Math.Pow(Xke / nm, X2o3) * tempa * tempa;
        nm = Xke / Math.Pow(am, 1.5);
        em = em - tempe;

        if (em >= 1.0 || em < -0.001)
            throw new InvalidOperationException($"SGP4 eccentricity out of range: {em}");
        if (em < 1.0e-6) em = 1.0e-6;

        mm = mm + _no_unkozai * templ;
        double xlm = mm + argpm + nodem;

        nodem = nodem % TwoPi;
        argpm = argpm % TwoPi;
        xlm = xlm % TwoPi;
        mm = (xlm - argpm - nodem) % TwoPi;

        // compute extra mean quantities
        double sinim = Math.Sin(inclm);
        double cosim = Math.Cos(inclm);

        // ---- long period periodics ----
        double axnl = em * Math.Cos(argpm);
        double temp5 = 1.0 / (am * (1.0 - em * em));
        double aynl = em * Math.Sin(argpm) + temp5 * _aycof;
        double xl = mm + argpm + nodem + temp5 * _xlcof * axnl;

        // ---- solve kepler's equation ----
        double u = (xl - nodem) % TwoPi;
        double eo1 = u;
        double tem5 = 9999.9;
        int ktr = 1;
        double sineo1 = 0.0, coseo1 = 0.0;
        while (Math.Abs(tem5) >= 1.0e-12 && ktr <= 10)
        {
            sineo1 = Math.Sin(eo1);
            coseo1 = Math.Cos(eo1);
            tem5 = 1.0 - coseo1 * axnl - sineo1 * aynl;
            tem5 = (u - aynl * coseo1 + axnl * sineo1 - eo1) / tem5;
            if (Math.Abs(tem5) >= 0.95)
                tem5 = tem5 > 0.0 ? 0.95 : -0.95;
            eo1 = eo1 + tem5;
            ktr++;
        }

        // ---- short period preliminary quantities ----
        double ecose = axnl * coseo1 + aynl * sineo1;
        double esine = axnl * sineo1 - aynl * coseo1;
        double el2 = axnl * axnl + aynl * aynl;
        double pl = am * (1.0 - el2);
        if (pl < 0.0)
            throw new InvalidOperationException($"SGP4 semi-latus rectum negative: {pl}");

        double rl = am * (1.0 - ecose);
        double rdotl = Math.Sqrt(am) * esine / rl;
        double rvdotl = Math.Sqrt(pl) / rl;
        double betal = Math.Sqrt(1.0 - el2);
        double temp6 = esine / (1.0 + betal);
        double sinu = am / rl * (sineo1 - aynl - axnl * temp6);
        double cosu = am / rl * (coseo1 - axnl + aynl * temp6);
        double su = Math.Atan2(sinu, cosu);
        double sin2u = (cosu + cosu) * sinu;
        double cos2u = 1.0 - 2.0 * sinu * sinu;
        double temp7 = 1.0 / pl;
        double temp1 = 0.5 * J2 * temp7;
        double temp2 = temp1 * temp7;

        // ---- update for short period periodics ----
        double cosisq = cosim * cosim;
        double con41 = 3.0 * cosisq - 1.0;
        double x1mth2 = 1.0 - cosisq;
        double x7thm1 = 7.0 * cosisq - 1.0;

        double mrt = rl * (1.0 - 1.5 * temp2 * betal * con41)
            + 0.5 * temp1 * x1mth2 * cos2u;
        su = su - 0.25 * temp2 * x7thm1 * sin2u;
        double xnode = nodem + 1.5 * temp2 * cosim * sin2u;
        double xinc = inclm + 1.5 * temp2 * cosim * sinim * cos2u;
        double mvt = rdotl - nm * temp1 * x1mth2 * sin2u / Xke;
        double rvdot = rvdotl + nm * temp1 * (x1mth2 * cos2u + 1.5 * con41) / Xke;

        // ---- orientation vectors ----
        double sinsu = Math.Sin(su);
        double cossu = Math.Cos(su);
        double snod = Math.Sin(xnode);
        double cnod = Math.Cos(xnode);
        double sini = Math.Sin(xinc);
        double cosi = Math.Cos(xinc);
        double xmx = -snod * cosi;
        double xmy = cnod * cosi;
        double ux = xmx * sinsu + cnod * cossu;
        double uy = xmy * sinsu + snod * cossu;
        double uz = sini * sinsu;
        double vx = xmx * cossu - cnod * sinsu;
        double vy = xmy * cossu - snod * sinsu;
        double vz = sini * cossu;

        // ---- position and velocity (in km and km/s) ----
        double mrtKm = mrt * RadiusEarthKm;
        double x = mrtKm * ux;
        double y = mrtKm * uy;
        double z = mrtKm * uz;
        double vkmps = RadiusEarthKm * Xke / 60.0;
        double xdot = (mvt * ux + rvdot * vx) * vkmps;
        double ydot = (mvt * uy + rvdot * vy) * vkmps;
        double zdot = (mvt * uz + rvdot * vz) * vkmps;

        return new TemeState(x, y, z, xdot, ydot, zdot);
    }

    /// <summary>
    /// Greenwich mean sidereal time (radians) for a given Julian date (UT1). Vallado's gstime.
    /// </summary>
    public static double GsTime(double jdut1)
    {
        double tut1 = (jdut1 - 2451545.0) / 36525.0;
        double temp = -6.2e-6 * tut1 * tut1 * tut1
            + 0.093104 * tut1 * tut1
            + (876600.0 * 3600.0 + 8640184.812866) * tut1
            + 67310.54841;
        temp = (temp * Deg2Rad / 240.0) % TwoPi;
        if (temp < 0.0) temp += TwoPi;
        return temp;
    }
}
