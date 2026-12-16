using System;
using System.Collections.Generic;

using Euc3D = BRIDGES.Geometry.Euclidean3D;


namespace BRIDGES.DataStructures.PolyhedralMeshes
{
    public static partial class MeshExtensions
    {
        #region VTraits : PositionTrait

        /// <summary>
        /// Computes the influence area of the vertex, according to the expected area type.
        /// </summary>
        /// <param name="vertex"> Vertex whose area to compute. </param>
        /// <param name="areaType"> Nature of the vertex area to compute. </param>
        /// <returns> The <see langword="double"/>-precision value of the area. </returns>
        /// <exception cref="NotImplementedException"> The type of vertex area provided is not implemented. </exception>
        public static double InfluenceArea<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits>.Vertex vertex, Euc3D.VertexAreaType areaType = Euc3D.VertexAreaType.VoronoiCell)
            where VTraits : VertexTraits.IPositionTrait
        {
            return areaType switch
            {
                Euc3D.VertexAreaType.Barycentric => InfluenceArea_Barycentric(vertex),
                Euc3D.VertexAreaType.VoronoiCell => InfluenceArea_VoronoiCell(vertex),
                _ => throw new NotImplementedException("The type of vertex area provided is not implemented."),
            };
        }


        private static double InfluenceArea_Barycentric<VTraits, ETraits, FTraits>(Mesh<VTraits, ETraits, FTraits>.Vertex vertex)
            where VTraits : VertexTraits.IPositionTrait
        {
            double result = 0.0;
            foreach (Mesh<VTraits, ETraits, FTraits>.Face adjacentFace in vertex.AdjacentFaces())
            {
                result += adjacentFace.Area() / (adjacentFace.FaceVertices().Count);
            }
            return result;
        }

        private static double InfluenceArea_VoronoiCell<VTraits, ETraits, FTraits>(Mesh<VTraits, ETraits, FTraits>.Vertex vertex)
            where VTraits : VertexTraits.IPositionTrait
        {
            double result = 0.0;
            foreach (Mesh<VTraits, ETraits, FTraits>.Face face in vertex.AdjacentFaces())
            {
                List<Euc3D.Point> faceVertexPosition = new List<Euc3D.Point>();
                foreach (Mesh<VTraits, ETraits, FTraits>.Vertex faceVertex in face.FaceVertices())
                {
                    faceVertexPosition.Add(faceVertex.Traits.Position);
                }

                int inFaceIndex = faceVertexPosition.IndexOf(vertex.Traits.Position);

                result += Euc3D.Polygon.AreaAt(faceVertexPosition, inFaceIndex, Euc3D.VertexAreaType.VoronoiCell);
            }

            return (result);
        }

        #endregion

        #region VTraits : IPositionTrait; FTraits : ITriangularTrait

        /// <summary>
        /// Computes the divergence of a normalised vector field 'X'.
        /// </summary>
        /// <param name="vertex"> Vertex on which the divergence is computed. </param>
        /// <param name="X"> Value of the vector field on each adjacent face of the vertex. </param>
        /// <returns> The divergence of the vector field. </returns>
        /// <exception cref="ArgumentException"> The number of vector values must be equal to the number of adjacent face of the vertex. </exception>
        public static double Divergence<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits>.Vertex vertex, IList<Euc3D.Vector> X)
            where VTraits : VertexTraits.IPositionTrait
            where FTraits : FaceTraits.ITriangularTrait
        {
            IReadOnlyList<Mesh<VTraits, ETraits, FTraits>.Face> adjacentFaces = vertex.AdjacentFaces();

            if (adjacentFaces.Count != X.Count) { throw new ArgumentException(nameof(X), "The number of vector values must be equal to the number of adjacent face of the vertex."); }

            var divX = 0.0;
            for (int i = 0; i < adjacentFaces.Count; i++)
            {
                Mesh<VTraits, ETraits, FTraits>.Face face = adjacentFaces[i];

                IReadOnlyList<Mesh<VTraits, ETraits, FTraits>.Vertex> faceVertices = face.FaceVertices();

                int i_V1, i_V2, i_V3;
                if (faceVertices[0].Equals(vertex)) { i_V1 = 0; i_V2 = 1; i_V3 = 2; }
                else if (faceVertices[1].Equals(vertex)) { i_V1 = 1; i_V2 = 2; i_V3 = 0; }
                else { i_V1 = 2; i_V2 = 0; i_V3 = 1; }

                Euc3D.Vector e1 = new Euc3D.Vector(faceVertices[i_V1].Traits.Position, faceVertices[i_V3].Traits.Position);
                Euc3D.Vector e2 = new Euc3D.Vector(faceVertices[i_V1].Traits.Position, faceVertices[i_V2].Traits.Position);

                Euc3D.Vector faceX = X[face.Index];

                double cotanTheta1 = Euc3D.Polygon.Cotan(faceVertices[i_V2].Traits.Position, faceVertices[i_V3].Traits.Position, faceVertices[i_V1].Traits.Position);
                double cotanTheta2 = Euc3D.Polygon.Cotan(faceVertices[i_V3].Traits.Position, faceVertices[i_V1].Traits.Position, faceVertices[i_V2].Traits.Position);

                divX += 0.5 * cotanTheta1 * Euc3D.Vector.DotProduct(e2, faceX);
                divX += 0.5 * cotanTheta2 * Euc3D.Vector.DotProduct(e1, faceX);
            }

            return divX;
        }

        #endregion
    }
}
