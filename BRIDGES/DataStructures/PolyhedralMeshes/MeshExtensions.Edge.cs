using System;
using System.Collections.Generic;

using Euc3D = BRIDGES.Geometry.Euclidean3D;


namespace BRIDGES.DataStructures.PolyhedralMeshes
{
    public static partial class MeshExtensions
    {
        #region VTraits : IPositionTrait; FTraits : ITriangularTrait

        /// <summary>
        /// Computes the cotan weight associated with the edge.
        /// </summary>
        /// <param name="edge"> The edge to operate from. </param>
        /// <returns> The value of the cotan weight. </returns>
        /// <exception cref="ArgumentException"> The edge is not manifold. </exception>
        public static double CotanWeight<VTraits, ETraits, FTraits>(this Mesh<VTraits, ETraits, FTraits>.Edge edge)
            where VTraits : VertexTraits.IPositionTrait
            where FTraits : FaceTraits.ITriangularTrait
        {
            IReadOnlyList<Mesh<VTraits, ETraits, FTraits>.Face> adjacentFaces = edge.AdjacentFaces();
            
            if (adjacentFaces.Count == 1 || adjacentFaces.Count == 2) 
            {
                double cotanWeight = 0d;
                foreach(var adjacentFace in adjacentFaces)
                {
                    IReadOnlyList<Mesh<VTraits, ETraits, FTraits>.Vertex> faceVertices = adjacentFace.FaceVertices();

                    // i_V1 is the (local) index in the list of face vertices, opposite to the considered edge
                    int i_V1, i_V2, i_V3; 
                    if (faceVertices[0].Equals(edge.Start))
                    {
                        if (faceVertices[1].Equals(edge.End)) { i_V1 = 2; i_V2 = 0; i_V3 = 1; }
                        else { i_V1 = 1; i_V2 = 2; i_V3 = 0; }
                    }
                    else if (faceVertices[1].Equals(edge.Start))
                    {
                        if (faceVertices[2].Equals(edge.End)) { i_V1 = 0; i_V2 = 1; i_V3 = 2; }
                        else { i_V1 = 2; i_V2 = 0; i_V3 = 1; }
                    }
                    else
                    {
                        if (faceVertices[0].Equals(edge.End)) { i_V1 = 1; i_V2 = 2; i_V3 = 0; }
                        else { i_V1 = 0; i_V2 = 1; i_V3 = 2; }
                    }

                    cotanWeight += 0.5 * Euc3D.Polygon.Cotan(faceVertices[i_V3].Traits.Position, faceVertices[i_V1].Traits.Position, faceVertices[i_V2].Traits.Position);
                }

                return cotanWeight;
            }
            else
            {
                throw new ArgumentException("The edge is not manifold", nameof(edge));
            }
        }

        #endregion
    }
}
